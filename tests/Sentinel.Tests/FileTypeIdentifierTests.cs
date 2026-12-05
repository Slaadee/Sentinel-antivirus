using Sentinel.Core.Scanning;
using Xunit;

namespace Sentinel.Tests;

public sealed class FileTypeIdentifierTests
{
    [Fact]
    public async Task IdentifyAsync_DetectsPeEvenWhenExtensionClaimsImage()
    {
        var path = Path.Combine(Path.GetTempPath(), "sentinel-type-" + Guid.NewGuid().ToString("N") + ".png");
        await File.WriteAllBytesAsync(path, [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00]);

        try
        {
            var result = await new FileTypeIdentifier().IdentifyAsync(path);
            Assert.Equal("PE", result.DetectedType);
            Assert.Equal("PNG", result.ExpectedType);
            Assert.True(result.ExtensionMismatch);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task IdentifyAsync_RecognizesPdfMagicBytes()
    {
        var path = Path.Combine(Path.GetTempPath(), "sentinel-type-" + Guid.NewGuid().ToString("N") + ".pdf");
        await File.WriteAllBytesAsync(path, System.Text.Encoding.ASCII.GetBytes("%PDF-1.7"));

        try
        {
            var result = await new FileTypeIdentifier().IdentifyAsync(path);
            Assert.Equal("PDF", result.DetectedType);
            Assert.False(result.ExtensionMismatch);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
