using Sentinel.Contracts.Scanning;

namespace Sentinel.Contracts.Incidents;

public enum IncidentStatus
{
    Open,
    Contained,
    Remediated,
    Restored,
    Closed
}

public sealed record Incident(
    string IncidentId,
    DateTimeOffset DetectedAtUtc,
    Verdict Verdict,
    int Score,
    string Policy,
    string PrimaryPath,
    string? PrimarySha256,
    IReadOnlyList<Evidence> Evidences,
    IncidentStatus Status = IncidentStatus.Open);

public sealed record ActionResult(
    bool Success,
    string ActionName,
    string Message,
    bool IsReversible,
    DateTimeOffset CompletedAtUtc,
    string? UndoData = null);
