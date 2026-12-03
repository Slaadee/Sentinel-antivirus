namespace Sentinel.Contracts.Monitoring;

/// <summary>
/// Normalized telemetry. Null means unavailable; never fabricate a sensor reading.
/// </summary>
public sealed record SystemSnapshot(
    DateTimeOffset CapturedAtUtc,
    double? CpuLoadPercent,
    double? CpuTemperatureCelsius,
    double? GpuLoadPercent,
    double? GpuTemperatureCelsius,
    double? MemoryUsedPercent);
