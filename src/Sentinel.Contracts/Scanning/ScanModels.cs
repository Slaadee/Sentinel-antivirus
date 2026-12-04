namespace Sentinel.Contracts.Scanning;

public enum Verdict
{
    Clean,
    Watch,
    Suspicious,
    LikelyMalicious,
    Malicious
}

public sealed record Evidence(
    string Layer,
    string RuleId,
    int Weight,
    double Confidence,
    string Explanation);

public sealed record ScanTarget(
    string Path,
    string? Sha256 = null,
    string? SourceProcess = null,
    DateTimeOffset? ObservedAtUtc = null);

public sealed record ScanResult(
    string Path,
    string Sha256,
    int Score,
    Verdict Verdict,
    IReadOnlyList<Evidence> Evidences);
