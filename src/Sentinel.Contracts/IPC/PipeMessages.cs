namespace Sentinel.Contracts.IPC;

/// <summary>
/// Versioned, deliberately narrow local IPC protocol. The first milestone exposes
/// status only; it cannot execute commands or change machine state.
/// </summary>
public sealed record PipeRequest(int Version, string Operation);

public sealed record PipeResponse(
    int Version,
    bool Success,
    string Status,
    DateTimeOffset? StartedAtUtc = null,
    string? Error = null,\n    Sentinel.Contracts.Monitoring.SystemSnapshot? Snapshot = null);
