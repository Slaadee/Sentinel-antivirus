using Sentinel.Contracts.Scanning;

namespace Sentinel.Core.Scanning;

/// <summary>
/// Coordinates fingerprinting, content-based type identification and an antivirus engine.
/// A file is only reported Clean when the configured engine explicitly completes cleanly.
/// </summary>
public sealed class FileScanPipeline(
    FileFingerprintService fingerprints,
    FileTypeIdentifier fileTypes,
    IFileScanEngine engine)
{
    public async Task<FileScanReport> ScanFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Scan target does not exist or is not a file.", fullPath);

        var hash = await fingerprints.GetSha256Async(fullPath, cancellationToken);
        var type = await fileTypes.IdentifyAsync(fullPath, cancellationToken);
        var evidence = new List<Evidence>();

        if (type.ExtensionMismatch)
        {
            evidence.Add(new Evidence(
                "FileType",
                "FILE_EXTENSION_MISMATCH",
                35,
                0.90,
                $"Extension suggests {type.ExpectedType}, but content signature indicates {type.DetectedType}."));
        }

        var engineResult = await engine.ScanAsync(fullPath, cancellationToken);
        var status = engineResult.Status switch
        {
            EngineScanStatus.Clean => FileScanStatus.Completed,
            EngineScanStatus.Detection => FileScanStatus.Detection,
            EngineScanStatus.Unavailable => FileScanStatus.EngineUnavailable,
            EngineScanStatus.TimedOut => FileScanStatus.TimedOut,
            _ => FileScanStatus.EngineError
        };

        if (engineResult.Status == EngineScanStatus.Detection)
        {
            evidence.Add(new Evidence(
                engineResult.Engine,
                "ANTIVIRUS_SIGNATURE_DETECTION",
                100,
                1.0,
                engineResult.Details ?? "The configured antivirus engine reported a detection."));
        }

        var verdict = engineResult.Status switch
        {
            EngineScanStatus.Detection => Verdict.Malicious,
            EngineScanStatus.Clean when type.ExtensionMismatch => Verdict.Suspicious,
            EngineScanStatus.Clean => Verdict.Clean,
            _ when type.ExtensionMismatch => Verdict.Suspicious,
            _ => Verdict.Watch
        };

        return new FileScanReport(
            fullPath, hash, type, status, verdict, evidence, engineResult.Details);
    }
}
