using Microsoft.Data.Sqlite;
using Sentinel.Core.Persistence;
using Sentinel.Core.Quarantine;
using Xunit;

namespace Sentinel.Tests;

public sealed class QuarantineRepositoryTests
{
    [Fact]
    public async Task Save_And_Find_Persists_Quarantine_Metadata()
    {
        var root = Path.Combine(Path.GetTempPath(), "sentinel-quarantine-db-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var dbPath = Path.Combine(root, "sentinel.db");
        try
        {
            var database = new SentinelDatabase(dbPath);
            await database.InitializeAsync();
            await using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath, Pooling = false }.ToString()))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO incidents
                        (incident_id, detected_at_utc, verdict, score, policy, primary_path, primary_sha256, status)
                    VALUES ('incident-1', $date, 'Suspicious', 70, 'Manual', 'C:\\sample.bin', $sha, 'Open');
                    """;
                command.Parameters.AddWithValue("$date", DateTimeOffset.UtcNow.ToString("O"));
                command.Parameters.AddWithValue("$sha", new string('A', 64));
                await command.ExecuteNonQueryAsync();
            }

            var item = new QuarantineItem("q-1", @"C:\sample.bin", @"C:\Sentinel\Quarantine\q-1.sntq",
                new string('A', 64), 123, DateTimeOffset.UtcNow);
            var repository = new QuarantineRepository(dbPath);
            await repository.SaveAsync("incident-1", item);
            var found = await repository.FindAsync("q-1");
            Assert.NotNull(found);
            Assert.Equal(item.Id, found.Id);
            Assert.Equal(item.OriginalPath, found.OriginalPath);
            Assert.Equal(item.VaultPath, found.VaultPath);
            Assert.Equal(item.Sha256, found.Sha256);
            Assert.Equal(item.Length, found.Length);
        }
        finally { SqliteConnection.ClearAllPools(); Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public async Task Save_Rejects_Unknown_Incident_Through_Foreign_Key()
    {
        var root = Path.Combine(Path.GetTempPath(), "sentinel-quarantine-db-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var dbPath = Path.Combine(root, "sentinel.db");
        try
        {
            await new SentinelDatabase(dbPath).InitializeAsync();
            var repository = new QuarantineRepository(dbPath);
            var item = new QuarantineItem("q-2", "original", "vault", new string('B', 64), 1, DateTimeOffset.UtcNow);
            await Assert.ThrowsAsync<SqliteException>(() => repository.SaveAsync("missing-incident", item));
        }
        finally { SqliteConnection.ClearAllPools(); Directory.Delete(root, recursive: true); }
    }
}
