namespace Sentinel.Contracts.Modules;

/// <summary>Common lifecycle contract for Sentinel modules.</summary>
public interface IModule
{
    string Id { get; }
    Task StartAsync(CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
    ModuleHealth GetHealth();
    object GetConfig();
}

public sealed record ModuleHealth(string Status, DateTimeOffset CheckedAtUtc, string? Details = null);
