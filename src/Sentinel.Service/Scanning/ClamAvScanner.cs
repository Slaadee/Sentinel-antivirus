using System.Diagnostics;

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
public sealed class ClamAvScanner(IConfiguration configuration, ILogger<ClamAvScanner> logger)
{
    private static readonly TimeSpan ScanTimeout = TimeSpan.FromMinutes(5);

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

            var stdoutTask = process.StandardOutput.ReadToEndAsync(linked.Token);
            var stderrTask = process.StandardError.ReadToEndAsync(linked.Token);

            try
            {
                await process.WaitForExitAsync(linked.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                TryKill(process);
                return new ScanOutcome(
                    ScanDisposition.TimedOut, fullTargetPath, "ClamAV",
                    Error: $"ClamAV exceeded the {ScanTimeout.TotalMinutes:0}-minute scan limit.");
            }
            catch (OperationCanceledException)
            {
                TryKill(process);
                throw;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            var output = string.Join(Environment.NewLine,
                new[] { stdout.Trim(), stderr.Trim() }.Where(value => value.Length > 0));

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
