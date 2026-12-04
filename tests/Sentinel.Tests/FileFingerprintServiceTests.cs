using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Sentinel.Core.Scanning;
using Xunit;

namespace Sentinel.Tests;

public sealed class FileFingerprintServiceTests
{
    [Fact]
    public async Task GetSha256Async_ReturnsExpectedDigest_AndUsesCache()
    {
        var root = Path.Combine(Path.GetTempPath(), "sentinel-hash-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var databasePath = Path.Combine(root, "sentinel.db");
        var targetPath = Path.Combine(root, "sample.bin");
        var bytes = new byte[] { 0, 1, 2, 3, 4, 5, 255 };
        await File.WriteAllBytesAsync(targetPath, bytes);

        try
        {
            var service = new FileFingerprintService(databasePath);
            await service.InitializeAsync();

            var expected = Convert.ToHexString(SHA256.HashData(bytes));
            var first = await service.GetSha256Async(targetPath);
            var second = await service.GetSha256Async(targetPath);

            Assert.Equal(expected, first);
            Assert.Equal(first, second);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task GetSha256Async_RecomputesWhenFileMetadataChanges()
    {
        var root = Path.Combine(Path.GetTempPath(), "sentinel-hash-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var databasePath = Path.Combine(root, "sentinel.db");
        var targetPath = Path.Combine(root, "sample.bin");

        try
        {
            var service = new FileFingerprintService(databasePath);
            await service.InitializeAsync();
            await File.WriteAllBytesAsync(targetPath, new byte[] { 1, 2, 3 });
            var first = await service.GetSha256Async(targetPath);

            await Task.Delay(25);
            await File.WriteAllBytesAsync(targetPath, new byte[] { 3, 2, 1, 0 });
            var second = await service.GetSha256Async(targetPath);

            Assert.NotEqual(first, second);
            Assert.Equal(Convert.ToHexString(SHA256.HashData(new byte[] { 3, 2, 1, 0 })), second);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(root, recursive: true);
        }
    }
}
