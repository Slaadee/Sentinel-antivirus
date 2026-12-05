namespace Sentinel.Core.Scanning;

public enum EngineScanStatus
{
    Clean,
    Detection,
    Unavailable,
    Error,
    TimedOut
}

public sealed record EngineScanResult(
    EngineScanStatus Status,
    string Engine,
    string? Details = null);

public interface IFileScanEngine
{
    Task<EngineScanResult> ScanAsync(string filePath, CancellationToken cancellationToken);
}

public enum FileScanStatus
{
    Completed,
    Detection,
    EngineUnavailable,
    EngineError,
    TimedOut
}

public sealed record FileScanReport(
    string Path,
    string Sha256,
    FileTypeInfo FileType,
    FileScanStatus Status,
    Sentinel.Contracts.Scanning.Verdict Verdict,
    IReadOnlyList<Sentinel.Contracts.Scanning.Evidence> Evidences,
    string? EngineDetails = null);
