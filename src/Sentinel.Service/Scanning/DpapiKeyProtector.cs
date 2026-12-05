using System.Security.Cryptography;
using Sentinel.Core.Quarantine;

namespace Sentinel.Service.Scanning;

/// <summary>Windows DPAPI machine-scope wrapper for quarantine data keys.</summary>
public sealed class DpapiKeyProtector : IQuarantineKeyProtector
{
    private static readonly byte[] Entropy = "Sentinel.Quarantine.Key.v1"u8.ToArray();

    public byte[] Protect(byte[] key) =>
        ProtectedData.Protect(key, Entropy, DataProtectionScope.LocalMachine);

    public byte[] Unprotect(byte[] protectedKey) =>
        ProtectedData.Unprotect(protectedKey, Entropy, DataProtectionScope.LocalMachine);
}
