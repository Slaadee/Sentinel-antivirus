using Microsoft.Data.Sqlite;

namespace Sentinel.Core.Quarantine;

/// <summary>Persists quarantine metadata. It never reads, moves, or deletes vault files.</summary>
public sealed class QuarantineRepository(string databasePath)
{
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = Path.GetFullPath(databasePath),
        Mode = SqliteOpenMode.ReadWriteCreate,
        Cache = SqliteCacheMode.Private,
        Pooling = false
    }.ToString();

    public async Task SaveAsync(string incidentId, QuarantineItem item, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(incidentId);
        ArgumentNullException.ThrowIfNull(item);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            await pragma.ExecuteNonQueryAsync(cancellationToken);
        }
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO quarantine_items
                (quarantine_id, incident_id, original_path, sha256, vault_path, created_at_utc, expires_at_utc, integrity_tag, length_bytes)
            VALUES
                ($id, $incident, $path, $sha, $vault, $created, NULL, $integrity, $length);
            """;
        command.Parameters.AddWithValue("$id", item.Id);
        command.Parameters.AddWithValue("$incident", incidentId);
        command.Parameters.AddWithValue("$path", item.OriginalPath);
        command.Parameters.AddWithValue("$sha", item.Sha256);
        command.Parameters.AddWithValue("$vault", item.VaultPath);
        command.Parameters.AddWithValue("$created", item.CreatedAtUtc.UtcDateTime.ToString("O"));
        // The per-chunk GCM tags authenticate the payload; this column stores the plaintext digest
        // as a stable integrity reference for database-to-vault consistency checks.
        command.Parameters.AddWithValue("$integrity", item.Sha256);
        command.Parameters.AddWithValue("$length", item.Length);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<QuarantineItem?> FindAsync(string quarantineId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(quarantineId);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT original_path, vault_path, sha256, created_at_utc, length_bytes
            FROM quarantine_items WHERE quarantine_id = $id LIMIT 1;
            """;
        command.Parameters.AddWithValue("$id", quarantineId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var created = DateTimeOffset.Parse(reader.GetString(3), System.Globalization.CultureInfo.InvariantCulture);
        var length = reader.GetInt64(4);
        return new QuarantineItem(quarantineId, reader.GetString(0), reader.GetString(1),
            reader.GetString(2), length, created);
    }
}
