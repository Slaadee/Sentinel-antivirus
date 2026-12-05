using Microsoft.Extensions.Logging.Abstractions;
using Sentinel.Core.Scanning;
using Xunit;

namespace Sentinel.Tests;

public sealed class ClamAvScannerAdapterTests
{
    [Fact]
    public async Task Adapter_Maps_Eicar_Detection_To_Detection()
    {
        var scannerPath = Environment.GetEnvironmentVariable("CLAMSCAN_PATH");
        if (string.IsNullOrWhiteSpace(scannerPath) || !File.Exists(scannerPath))
            return; // The dedicated CI job supplies ClamAV; local runs may not.

        var directory = Path.Combine(Path.GetTempPath(), "Sentinel-ClamAV-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var fixture = Path.Combine(directory, "eicar.com.txt");
        try
        {
            await File.WriteAllTextAsync(fixture,
                @"X5O!P%@AP[4\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*",
                System.Text.Encoding.ASCII);

            var adapter = new ClamAvScanner(scannerPath, NullLogger<ClamAvScanner>.Instance);
            var result = await adapter.ScanAsync(fixture, CancellationToken.None);

            Assert.Equal(EngineScanStatus.Detection, result.Status);
            Assert.Equal("ClamAV", result.Engine);
            Assert.Contains("FOUND", result.Details ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Adapter_Reports_Unavailable_When_Executable_Is_Missing()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Sentinel-ClamAV-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var fixture = Path.Combine(directory, "clean.txt");
        await File.WriteAllTextAsync(fixture, "harmless test content");
        try
        {
            var adapter = new ClamAvScanner(
                Path.Combine(directory, "does-not-exist"),
                NullLogger<ClamAvScanner>.Instance);

            var result = await adapter.ScanAsync(fixture, CancellationToken.None);

            Assert.Equal(EngineScanStatus.Unavailable, result.Status);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
