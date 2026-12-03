using Sentinel.Contracts.Modules;

namespace Sentinel.Core.Modules;

/// <summary>
/// Explicit registry for module lifecycle. A later milestone adds supervised
/// start/stop and fault isolation; failures must never be silently swallowed.
/// </summary>
public sealed class ModuleRegistry
{
    private readonly Dictionary<string, IModule> _modules = new(StringComparer.Ordinal);

    public IReadOnlyCollection<IModule> Modules => _modules.Values;

    public void Register(IModule module)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (!_modules.TryAdd(module.Id, module))
            throw new InvalidOperationException($"Module '{module.Id}' is already registered.");
    }
}
