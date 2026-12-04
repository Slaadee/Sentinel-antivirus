using Microsoft.Data.Sqlite;
using Sentinel.Core.Persistence;
using Xunit;

namespace Sentinel.Tests;

public sealed class SentinelDatabaseTests
{
    [Fact]
    public async Task Initialize_CreatesExpectedTables()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sentinel-{Guid.NewGuid():N}.db");
        try
        {
            var database = new SentinelDatabase(path);
            await database.InitializeAsync();

            await using (var connection = new SqliteConnection(
                new SqliteConnectionStringBuilder { DataSource = path }.ToString()))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name;";
                var names = new List<string>();
                await using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                        names.Add(reader.GetString(0));
                }

                Assert.Contains("events", names);
                Assert.Contains("detections", names);
                Assert.Contains("incidents", names);
                Assert.Contains("evidences", names);
                Assert.Contains("actions", names);
                Assert.Contains("quarantine_items", names);
                Assert.Contains("trust_list", names);
                Assert.Contains("rule_packs", names);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public async Task Initialize_IsIdempotent()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sentinel-{Guid.NewGuid():N}.db");
        try
        {
            var database = new SentinelDatabase(path);
            await database.InitializeAsync();
            await database.InitializeAsync();

            await using (var connection = new SqliteConnection(
                new SqliteConnectionStringBuilder { DataSource = path }.ToString()))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='incidents';";
                Assert.Equal(1L, (long)(await command.ExecuteScalarAsync())!);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void ScanResultAndEvidence_PreserveExplainableVerdict()
    {
        var evidence = new Sentinel.Contracts.Scanning.Evidence(
            "signature", "EICAR-TEST", 100, 1.0, "Harmless test signature matched");
        var result = new Sentinel.Contracts.Scanning.ScanResult(
            "sample.txt", new string('a', 64), 100,
            Sentinel.Contracts.Scanning.Verdict.Malicious, [evidence]);

        Assert.Equal(100, result.Score);
        Assert.Equal("EICAR-TEST", Assert.Single(result.Evidences).RuleId);
    }
}
