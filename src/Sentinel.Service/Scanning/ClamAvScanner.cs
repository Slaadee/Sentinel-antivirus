using System.Diagnostics;
using Sentinel.Core.Scanning;

namespace Sentinel.Service.Scanning;

public enum ScanDisposition
{
    CleanByConfiguredEngine,
    Detection,
    EngineUnavailable,
    ScanError,
    TimedOut
}

public sealed record ScanOutcome(
    ScanDisposition Disposition,
    string TargetPath,
    string Engine,
    string? EngineOutput = null,
    string? Error = null);

/// <summary>
/// Runs an explicitly configured ClamAV clamscan executable as a separate process.
/// This adapter never deletes, moves, or quarantines files.
/// </summary>
public sealed class ClamAvScanner(IConfiguration configuration, ILogger<ClamAvScanner> logger) : IFileScanEngine
{
    private static readonly TimeSpan ScanTimeout = TimeSpan.FromMinutes(5);
    private const int MaxCapturedOutputCharacters = 256 * 1024;

    public async Task<EngineScanResult> ScanAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        var outcome = await ScanFileAsync(filePath, cancellationToken);
        var status = outcome.Disposition switch
        {
            ScanDisposition.CleanByConfiguredEngine => EngineScanStatus.Clean,
            ScanDisposition.Detection => EngineScanStatus.Detection,
            ScanDisposition.EngineUnavailable => EngineScanStatus.Unavailable,
            ScanDisposition.TimedOut => EngineScanStatus.TimedOut,
            _ => EngineScanStatus.Error
        };

        return new EngineScanResult(
            status,
            outcome.Engine,
            outcome.EngineOutput ?? outcome.Error);
    }

    public Task<ScanOutcome> ScanFileAsync(
        string targetPath,
        CancellationToken cancellationToken = default) =>
        ScanPathAsync(targetPath, cancellationToken);

    public async Task<ScanOutcome> ScanPathAsync(
        string targetPath,
        CancellationToken cancellationToken = default)
    {
        var fullTargetPath = Path.GetFullPath(targetPath);
        if (!File.Exists(fullTargetPath) && !Directory.Exists(fullTargetPath))
        {
            return new ScanOutcome(
                ScanDisposition.ScanError, fullTargetPath, "ClamAV",
                Error: "Target is not an existing file or directory.");
        }

        var executable = configuration["Sentinel:Scanner:ClamScanPath"];
        if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
        {
            return new ScanOutcome(
                ScanDisposition.EngineUnavailable, fullTargetPath, "ClamAV",
                Error: "ClamAV clamscan is not configured or the executable does not exist.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = Path.GetFullPath(executable),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        // ArgumentList avoids shell interpretation of user-controlled paths.
        startInfo.ArgumentList.Add("--infected");
        startInfo.ArgumentList.Add("--no-summary");
        startInfo.ArgumentList.Add("--stdout");
        startInfo.ArgumentList.Add(fullTargetPath);

        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start())
            {
                return new ScanOutcome(
                    ScanDisposition.ScanError, fullTargetPath, "ClamAV",
                    Error: "The scanner process could not be started.");
            }

            using var timeout = new CancellationTokenSource(ScanTimeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken, timeout.Token);

            // Drain both redirected streams concurrently to avoid process deadlocks,
            // but cap retained output so a large directory scan cannot exhaust memory.
            var stdoutTask = ReadBoundedAsync(
                process.StandardOutput, MaxCapturedOutputCharacters, linked.Token);
            var stderrTask = ReadBoundedAsync(
                process.StandardError, MaxCapturedOutputCharacters, linked.Token);

            try
            {
                await process.WaitForExitAsync(linked.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                TryKill(process);
                await ObserveOutputTasksAsync(stdoutTask, stderrTask);
                return new ScanOutcome(
                    ScanDisposition.TimedOut, fullTargetPath, "ClamAV",
                    Error: $"ClamAV exceeded the {ScanTimeout.TotalMinutes:0}-minute scan limit.");
            }
            catch (OperationCanceledException)
            {
                TryKill(process);
                await ObserveOutputTasksAsync(stdoutTask, stderrTask);
                throw;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            var output = string.Join(Environment.NewLine,
                new[] { stdout.Text.Trim(), stderr.Text.Trim() }.Where(value => value.Length > 0));
            if (stdout.Truncated || stderr.Truncated)
            {
                output += Environment.NewLine + "[Sentinel: sortie tronquée après la limite de sécurité]";
            }

            return process.ExitCode switch
            {
                0 => new ScanOutcome(
                    ScanDisposition.CleanByConfiguredEngine, fullTargetPath, "ClamAV",
                    EngineOutput: output),
                1 when output.Contains("FOUND", StringComparison.OrdinalIgnoreCase) =>
                    new ScanOutcome(
                        ScanDisposition.Detection, fullTargetPath, "ClamAV",
                        EngineOutput: output),
                1 => new ScanOutcome(
                    ScanDisposition.ScanError, fullTargetPath, "ClamAV",
                    EngineOutput: output,
                    Error: "ClamAV returned its detection exit code without a recognizable detection line."),
                _ => new ScanOutcome(
                    ScanDisposition.ScanError, fullTargetPath, "ClamAV",
                    EngineOutput: output,
                    Error: $"ClamAV exited with code {process.ExitCode}.")
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is InvalidOperationException or System.ComponentModel.Win32Exception or IOException)
        {
            logger.LogWarning(exception, "ClamAV scan failed for {TargetPath}", fullTargetPath);
            return new ScanOutcome(
                ScanDisposition.ScanError, fullTargetPath, "ClamAV",
                Error: exception.Message);
        }
    }

    private static async Task<(string Text, bool Truncated)> ReadBoundedAsync(
        StreamReader reader, int maxCharacters, CancellationToken cancellationToken)
    {
        var captured = new System.Text.StringBuilder(Math.Min(maxCharacters, 8192));
        var buffer = new char[8192];
        var truncated = false;

        while (true)
        {
            var count = await reader.ReadAsync(buffer.AsMemory(), cancellationToken);
            if (count == 0)
                break;

            var remaining = maxCharacters - captured.Length;
            if (remaining > 0)
                captured.Append(buffer, 0, Math.Min(count, remaining));
            if (count > remaining)
                truncated = true;
        }

        return (captured.ToString(), truncated);
    }

    private static async Task ObserveOutputTasksAsync(
        Task<(string Text, bool Truncated)> stdoutTask,
        Task<(string Text, bool Truncated)> stderrTask)
    {
        try
        {
            await Task.WhenAll(stdoutTask, stderrTask);
        }
        catch (OperationCanceledException)
        {
            // Expected when the scan timeout or caller cancellation stops stream draining.
        }
        catch (IOException)
        {
            // The killed scanner may close redirected streams while they are being drained.
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // The process exited between the check and the kill request.
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // The process is already terminating or the OS denied the kill request.
        }
    }
}
