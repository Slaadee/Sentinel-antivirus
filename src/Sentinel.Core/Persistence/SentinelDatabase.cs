using Microsoft.Data.Sqlite;

namespace Sentinel.Core.Persistence;

/// <summary>
/// Creates and initializes Sentinel's local incident database.
/// Schema initialization is idempotent; this class does not perform remediation.
/// </summary>
public sealed class SentinelDatabase(string databasePath)
{
    private readonly string _connectionString = BuildConnectionString(databasePath);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            await pragma.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.Transaction = (SqliteTransaction)transaction;
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS events (
                event_id TEXT PRIMARY KEY,
                occurred_at_utc TEXT NOT NULL,
                event_type TEXT NOT NULL,
                source_process TEXT,
                payload_json TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS detections (
                detection_id TEXT PRIMARY KEY,
                detected_at_utc TEXT NOT NULL,
                path TEXT NOT NULL,
                sha256 TEXT,
                verdict TEXT NOT NULL,
                score INTEGER NOT NULL CHECK (score BETWEEN 0 AND 100)
            );

            CREATE TABLE IF NOT EXISTS incidents (
                incident_id TEXT PRIMARY KEY,
                detected_at_utc TEXT NOT NULL,
                verdict TEXT NOT NULL,
                score INTEGER NOT NULL CHECK (score BETWEEN 0 AND 100),
                policy TEXT NOT NULL,
                primary_path TEXT NOT NULL,
                primary_sha256 TEXT,
                status TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS evidences (
                evidence_id TEXT PRIMARY KEY,
                incident_id TEXT NOT NULL,
                layer TEXT NOT NULL,
                rule_id TEXT NOT NULL,
                weight INTEGER NOT NULL,
                confidence REAL NOT NULL CHECK (confidence BETWEEN 0 AND 1),
                explanation TEXT NOT NULL,
                FOREIGN KEY (incident_id) REFERENCES incidents(incident_id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS actions (
                action_id TEXT PRIMARY KEY,
                incident_id TEXT NOT NULL,
                action_name TEXT NOT NULL,
                completed_at_utc TEXT NOT NULL,
                succeeded INTEGER NOT NULL CHECK (succeeded IN (0, 1)),
                reversible INTEGER NOT NULL CHECK (reversible IN (0, 1)),
                result_message TEXT NOT NULL,
                undo_data TEXT,
                FOREIGN KEY (incident_id) REFERENCES incidents(incident_id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS quarantine_items (
                quarantine_id TEXT PRIMARY KEY,
                incident_id TEXT NOT NULL,
                original_path TEXT NOT NULL,
                sha256 TEXT NOT NULL,
                vault_path TEXT NOT NULL,
                created_at_utc TEXT NOT NULL,
                expires_at_utc TEXT,
                integrity_tag TEXT NOT NULL,
                length_bytes INTEGER NOT NULL DEFAULT -1,
                FOREIGN KEY (incident_id) REFERENCES incidents(incident_id)
            );

            CREATE TABLE IF NOT EXISTS trust_list (
                sha256 TEXT PRIMARY KEY,
                added_at_utc TEXT NOT NULL,
                note TEXT
            );

            CREATE TABLE IF NOT EXISTS rule_packs (
                pack_id TEXT PRIMARY KEY,
                version TEXT NOT NULL,
                installed_at_utc TEXT NOT NULL,
                signer_thumbprint TEXT NOT NULL,
                content_sha256 TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS ix_events_occurred_at ON events(occurred_at_utc);
            CREATE INDEX IF NOT EXISTS ix_detections_sha256 ON detections(sha256);
            CREATE INDEX IF NOT EXISTS ix_incidents_detected_at ON incidents(detected_at_utc);
            CREATE INDEX IF NOT EXISTS ix_evidences_incident_id ON evidences(incident_id);
            CREATE INDEX IF NOT EXISTS ix_actions_incident_id ON actions(incident_id);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);

        // Additive migration for databases created by earlier Sentinel builds.
        await using (var columns = connection.CreateCommand())
        {
            columns.Transaction = (SqliteTransaction)transaction;
            columns.CommandText = "PRAGMA table_info(quarantine_items);";
            await using var reader = await columns.ExecuteReaderAsync(cancellationToken);
            var hasLength = false;
            while (await reader.ReadAsync(cancellationToken))
                if (string.Equals(reader.GetString(1), "length_bytes", StringComparison.OrdinalIgnoreCase))
                    hasLength = true;
            await reader.CloseAsync();
            if (!hasLength)
            {
                await using var migration = connection.CreateCommand();
                migration.Transaction = (SqliteTransaction)transaction;
                migration.CommandText = "ALTER TABLE quarantine_items ADD COLUMN length_bytes INTEGER NOT NULL DEFAULT -1;";
                await migration.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static string BuildConnectionString(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            Pooling = true
        }.ToString();
    }
}
