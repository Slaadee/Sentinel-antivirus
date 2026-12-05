using System.Security.Cryptography;
using Sentinel.Core.Quarantine;
using Xunit;

namespace Sentinel.Tests;

public sealed class QuarantineVaultTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(37)]
    [InlineData(1048593)]
    public async Task Store_Then_Restore_Preserves_Exact_Bytes(int length)
    {
        var root = Path.Combine(Path.GetTempPath(), "sentinel-vault-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var source = Path.Combine(root, "source.bin");
        var restored = Path.Combine(root, "restored.bin");
        var bytes = RandomNumberGenerator.GetBytes(length);
        await File.WriteAllBytesAsync(source, bytes);
        try
        {
            var vault = new QuarantineVault(new TestKeyProtector());
            var item = await vault.StoreAsync(source, Path.Combine(root, "vault"));
            Assert.True(File.Exists(source)); // Store is non-destructive.
            Assert.NotEqual(Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToHexString(await File.ReadAllBytesAsync(item.VaultPath)));
            await vault.RestoreAsync(item, restored);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(restored));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public async Task Restore_Rejects_Tampered_Ciphertext_And_Leaves_No_Output()
    {
        var root = Path.Combine(Path.GetTempPath(), "sentinel-vault-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var source = Path.Combine(root, "source.bin");
        var restored = Path.Combine(root, "restored.bin");
        await File.WriteAllBytesAsync(source, RandomNumberGenerator.GetBytes(128));
        try
        {
            var vault = new QuarantineVault(new TestKeyProtector());
            var item = await vault.StoreAsync(source, Path.Combine(root, "vault"));
            var bytes = await File.ReadAllBytesAsync(item.VaultPath);
            bytes[^1] ^= 0x01;
            await File.WriteAllBytesAsync(item.VaultPath, bytes);
            await Assert.ThrowsAnyAsync<CryptographicException>(() => vault.RestoreAsync(item, restored));
            Assert.False(File.Exists(restored));
            Assert.True(File.Exists(source));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public async Task Restore_Refuses_To_Overwrite_Existing_File()
    {
        var root = Path.Combine(Path.GetTempPath(), "sentinel-vault-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var source = Path.Combine(root, "source.bin");
        var restored = Path.Combine(root, "restored.bin");
        await File.WriteAllTextAsync(source, "safe");
        await File.WriteAllTextAsync(restored, "keep me");
        try
        {
            var vault = new QuarantineVault(new TestKeyProtector());
            var item = await vault.StoreAsync(source, Path.Combine(root, "vault"));
            await Assert.ThrowsAsync<IOException>(() => vault.RestoreAsync(item, restored));
            Assert.Equal("keep me", await File.ReadAllTextAsync(restored));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private sealed class TestKeyProtector : IQuarantineKeyProtector
    {
        public byte[] Protect(byte[] key) => key.ToArray();
        public byte[] Unprotect(byte[] protectedKey) => protectedKey.ToArray();
    }
}
