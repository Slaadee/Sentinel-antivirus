using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace Sentinel.Core.Scanning;

/// <summary>
/// Computes SHA-256 fingerprints and caches them by canonical path and file metadata.
/// The file is checked before and after hashing to detect concurrent modifications.
/// </summary>
public sealed class FileFingerprintService
{
    private readonly string _connectionString;

    public FileFingerprintService(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        var fullDatabasePath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullDatabasePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullDatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            Pooling = true
        }.ToString();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS file_hash_cache (
                canonical_path TEXT PRIMARY KEY,
                file_length INTEGER NOT NULL,
                last_write_utc_ticks INTEGER NOT NULL,
                sha256 TEXT NOT NULL,
                computed_at_utc TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_file_hash_cache_sha256
                ON file_hash_cache(sha256);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<string> GetSha256Async(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var fullPath = Path.GetFullPath(filePath);
        var before = new FileInfo(fullPath);
        if (!before.Exists)
            throw new FileNotFoundException("Fingerprint target does not exist.", fullPath);

        var length = before.Length;
        var lastWriteTicks = before.LastWriteTimeUtc.Ticks;

        var cached = await TryGetCachedAsync(fullPath, length, lastWriteTicks, cancellationToken);
        if (cached is not null)
            return cached;

        string hash;
        await using (var stream = new FileStream(
            fullPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 128 * 1024,
            options: FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            using var sha = SHA256.Create();
            var digest = await sha.ComputeHashAsync(stream, cancellationToken);
            hash = Convert.ToHexString(digest);
        }

        var after = new FileInfo(fullPath);
        after.Refresh();
        if (!after.Exists || after.Length != length ||
            after.LastWriteTimeUtc.Ticks != lastWriteTicks)
        {
            throw new IOException("File changed while its SHA-256 fingerprint was being computed; retry the scan.");
        }

        await StoreAsync(fullPath, length, lastWriteTicks, hash, cancellationToken);
        return hash;
    }

    private async Task<string?> TryGetCachedAsync(
        string path, long length, long lastWriteTicks, CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT sha256 FROM file_hash_cache
            WHERE canonical_path = $path
              AND file_length = $length
              AND last_write_utc_ticks = $ticks
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$path", path);
        command.Parameters.AddWithValue("$length", length);
        command.Parameters.AddWithValue("$ticks", lastWriteTicks);
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }

    private async Task StoreAsync(
        string path, long length, long lastWriteTicks, string hash,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO file_hash_cache
                (canonical_path, file_length, last_write_utc_ticks, sha256, computed_at_utc)
            VALUES ($path, $length, $ticks, $hash, $computed)
            ON CONFLICT(canonical_path) DO UPDATE SET
                file_length = excluded.file_length,
                last_write_utc_ticks = excluded.last_write_utc_ticks,
                sha256 = excluded.sha256,
                computed_at_utc = excluded.computed_at_utc;
            """;
        command.Parameters.AddWithValue("$path", path);
        command.Parameters.AddWithValue("$length", length);
        command.Parameters.AddWithValue("$ticks", lastWriteTicks);
        command.Parameters.AddWithValue("$hash", hash);
        command.Parameters.AddWithValue("$computed", DateTimeOffset.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
