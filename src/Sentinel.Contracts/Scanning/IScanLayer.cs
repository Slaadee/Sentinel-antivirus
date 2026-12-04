namespace Sentinel.Contracts.Scanning;

public interface IScanLayer
{
    string Name { get; }
    int Priority { get; }

    Task<IReadOnlyList<Evidence>> AnalyzeAsync(
        ScanTarget target,
        CancellationToken cancellationToken);
}
