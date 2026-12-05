using Sentinel.Core.Scanning;
using Sentinel.Contracts.Scanning;
using Xunit;

namespace Sentinel.Tests;

public sealed class FileScanPipelineTests
{
    [Fact]
    public async Task ScanFileAsync_ReportsCleanOnlyAfterEngineCleanResult()
    {
        var fixture = await PipelineFixture.CreateAsync(
            ".pdf", System.Text.Encoding.ASCII.GetBytes("%PDF-1.7"),
            new EngineScanResult(EngineScanStatus.Clean, "FakeAV", "No detection"));

        try
        {
            var report = await fixture.Pipeline.ScanFileAsync(fixture.TargetPath);
            Assert.Equal(FileScanStatus.Completed, report.Status);
            Assert.Equal(Verdict.Clean, report.Verdict);
            Assert.Equal(64, report.Sha256.Length);
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    [Fact]
    public async Task ScanFileAsync_NeverReportsCleanWhenEngineIsUnavailable()
    {
        var fixture = await PipelineFixture.CreateAsync(
            ".pdf", System.Text.Encoding.ASCII.GetBytes("%PDF-1.7"),
            new EngineScanResult(EngineScanStatus.Unavailable, "ClamAV", "Not installed"));

        try
        {
            var report = await fixture.Pipeline.ScanFileAsync(fixture.TargetPath);
            Assert.Equal(FileScanStatus.EngineUnavailable, report.Status);
            Assert.NotEqual(Verdict.Clean, report.Verdict);
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    [Fact]
    public async Task ScanFileAsync_CombinesTypeMismatchAndEngineDetection()
    {
        var fixture = await PipelineFixture.CreateAsync(
            ".png", [0x4D, 0x5A, 0x90, 0x00],
            new EngineScanResult(EngineScanStatus.Detection, "ClamAV", "Eicar-Test-Signature FOUND"));

        try
        {
            var report = await fixture.Pipeline.ScanFileAsync(fixture.TargetPath);
            Assert.Equal(FileScanStatus.Detection, report.Status);
            Assert.Equal(Verdict.Malicious, report.Verdict);
            Assert.Contains(report.Evidences, item => item.RuleId == "FILE_EXTENSION_MISMATCH");
            Assert.Contains(report.Evidences, item => item.RuleId == "ANTIVIRUS_SIGNATURE_DETECTION");
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    private sealed class FakeEngine(EngineScanResult result) : IFileScanEngine
    {
        public Task<EngineScanResult> ScanAsync(string filePath, CancellationToken cancellationToken) =>
            Task.FromResult(result);
    }

    private sealed class PipelineFixture : IAsyncDisposable
    {
        private readonly string _root;
        public string TargetPath { get; }
        public FileScanPipeline Pipeline { get; }

        private PipelineFixture(string root, string targetPath, FileScanPipeline pipeline)
        {
            _root = root;
            TargetPath = targetPath;
            Pipeline = pipeline;
        }

        public static async Task<PipelineFixture> CreateAsync(
            string extension, byte[] bytes, EngineScanResult engineResult)
        {
            var root = Path.Combine(Path.GetTempPath(), "sentinel-pipeline-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var databasePath = Path.Combine(root, "sentinel.db");
            var targetPath = Path.Combine(root, "sample" + extension);
            await File.WriteAllBytesAsync(targetPath, bytes);
            var fingerprints = new FileFingerprintService(databasePath);
            await fingerprints.InitializeAsync();
            var pipeline = new FileScanPipeline(
                fingerprints, new FileTypeIdentifier(), new FakeEngine(engineResult));
            return new PipelineFixture(root, targetPath, pipeline);
        }

        public ValueTask DisposeAsync()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(_root, recursive: true);
            return ValueTask.CompletedTask;
        }
    }
}
