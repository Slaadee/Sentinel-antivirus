namespace Sentinel.Core.Quarantine;

/// <summary>Protects per-item data-encryption keys using an OS-backed key store.</summary>
public interface IQuarantineKeyProtector
{
    byte[] Protect(byte[] key);
    byte[] Unprotect(byte[] protectedKey);
}
