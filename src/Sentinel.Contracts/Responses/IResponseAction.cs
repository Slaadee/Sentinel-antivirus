using Sentinel.Contracts.Incidents;

namespace Sentinel.Contracts.Responses;

public interface IResponseAction
{
    string Name { get; }
    bool IsReversible { get; }

    Task<ActionResult> ExecuteAsync(
        Incident incident,
        CancellationToken cancellationToken);

    Task<ActionResult> UndoAsync(
        Incident incident,
        CancellationToken cancellationToken);
}
