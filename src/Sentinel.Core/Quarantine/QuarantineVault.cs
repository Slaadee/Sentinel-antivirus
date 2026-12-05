using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Sentinel.Core.Quarantine;

/// <summary>
/// Chunked AES-256-GCM quarantine container. Writes are staged and atomically published;
/// restoration is staged, hash-verified, then atomically published. This class never deletes
/// or moves the original source file.
/// </summary>
public sealed class QuarantineVault(IQuarantineKeyProtector keyProtector)
{
    private static readonly byte[] Magic = "SNTQ"u8.ToArray();
    private const byte Version = 1;
    private const int ChunkSize = 1024 * 1024;
    private const int NoncePrefixSize = 8;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int MaxProtectedKeySize = 16 * 1024;

    public async Task<QuarantineItem> StoreAsync(
        string sourcePath, string vaultDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(vaultDirectory);
        var source = Path.GetFullPath(sourcePath);
        var info = new FileInfo(source);
        if (!info.Exists) throw new FileNotFoundException("Quarantine source not found.", source);
        Directory.CreateDirectory(vaultDirectory);

        var id = Guid.NewGuid().ToString("N");
        var destination = Path.Combine(Path.GetFullPath(vaultDirectory), id + ".sntq");
        var staging = destination + ".partial";
        var key = RandomNumberGenerator.GetBytes(KeySize);
        var noncePrefix = RandomNumberGenerator.GetBytes(NoncePrefixSize);
        var wrappedKey = keyProtector.Protect(key);
        if (wrappedKey.Length is 0 or > MaxProtectedKeySize)
            throw new CryptographicException("Protected key envelope has an invalid size.");

        try
        {
            using var aes = new AesGcm(key, TagSize);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read,
                ChunkSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
            await using var output = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                ChunkSize, FileOptions.Asynchronous | FileOptions.WriteThrough);

            var header = BuildHeader(info.Length, noncePrefix, wrappedKey);
            await output.WriteAsync(header, cancellationToken);
            var plain = new byte[ChunkSize];
            var cipher = new byte[ChunkSize];
            var tag = new byte[TagSize];
            uint counter = 0;
            long total = 0;
            while (true)
            {
                var read = await input.ReadAsync(plain.AsMemory(), cancellationToken);
                if (read == 0) break;
                if (counter == uint.MaxValue) throw new IOException("Quarantine item exceeds nonce counter capacity.");
                hash.AppendData(plain, 0, read);
                var nonce = BuildNonce(noncePrefix, counter);
                var aad = BuildAad(header, counter, read);
                aes.Encrypt(nonce, plain.AsSpan(0, read), cipher.AsSpan(0, read), tag, aad);
                var lengthBytes = new byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(lengthBytes, read);
                await output.WriteAsync(lengthBytes, cancellationToken);
                await output.WriteAsync(cipher.AsMemory(0, read), cancellationToken);
                await output.WriteAsync(tag, cancellationToken);
                total += read;
                counter++;
            }

            if (total != info.Length) throw new IOException("Source file size changed during quarantine.");
            var sha256 = Convert.ToHexString(hash.GetHashAndReset());
            await output.FlushAsync(cancellationToken);
            output.Flush(flushToDisk: true);
            await output.DisposeAsync();
            File.Move(staging, destination);
            return new QuarantineItem(id, source, destination, sha256, total, DateTimeOffset.UtcNow);
        }
        catch
        {
            TryDelete(staging);
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public async Task RestoreAsync(
        QuarantineItem item, string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        var vaultPath = Path.GetFullPath(item.VaultPath);
        var destination = Path.GetFullPath(destinationPath);
        if (!File.Exists(vaultPath)) throw new FileNotFoundException("Quarantine item not found.", vaultPath);
        if (File.Exists(destination)) throw new IOException("Restore destination already exists; refusing to overwrite it.");
        var directory = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(directory);
        var staging = Path.Combine(directory, "." + Path.GetFileName(destination) + "." + Guid.NewGuid().ToString("N") + ".restore");
        byte[]? key = null;
        try
        {
            await using var input = new FileStream(vaultPath, FileMode.Open, FileAccess.Read, FileShare.Read,
                ChunkSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var fixedHeader = new byte[4 + 1 + 8 + NoncePrefixSize + 4];
            await ReadExactlyAsync(input, fixedHeader, cancellationToken);
            if (!fixedHeader.AsSpan(0, 4).SequenceEqual(Magic) || fixedHeader[4] != Version)
                throw new CryptographicException("Unsupported or invalid quarantine container.");
            var originalLength = BinaryPrimitives.ReadInt64LittleEndian(fixedHeader.AsSpan(5, 8));
            if (originalLength < 0 || originalLength != item.Length)
                throw new CryptographicException("Quarantine metadata length mismatch.");
            var noncePrefix = fixedHeader.AsSpan(13, NoncePrefixSize).ToArray();
            var wrappedLength = BinaryPrimitives.ReadInt32LittleEndian(fixedHeader.AsSpan(21, 4));
            if (wrappedLength is <= 0 or > MaxProtectedKeySize)
                throw new CryptographicException("Invalid protected-key envelope length.");
            var wrappedKey = new byte[wrappedLength];
            await ReadExactlyAsync(input, wrappedKey, cancellationToken);
            key = keyProtector.Unprotect(wrappedKey);
            if (key.Length != KeySize) throw new CryptographicException("Invalid AES key length.");

            var header = new byte[fixedHeader.Length + wrappedKey.Length];
            Buffer.BlockCopy(fixedHeader, 0, header, 0, fixedHeader.Length);
            Buffer.BlockCopy(wrappedKey, 0, header, fixedHeader.Length, wrappedKey.Length);
            using var aes = new AesGcm(key, TagSize);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using var output = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                ChunkSize, FileOptions.Asynchronous | FileOptions.WriteThrough);
            var cipher = new byte[ChunkSize];
            var plain = new byte[ChunkSize];
            long total = 0;
            uint counter = 0;
            while (total < originalLength)
            {
                var lengthBytes = new byte[4];
                await ReadExactlyAsync(input, lengthBytes, cancellationToken);
                var length = BinaryPrimitives.ReadInt32LittleEndian(lengthBytes);
                var expected = (int)Math.Min(ChunkSize, originalLength - total);
                if (length != expected) throw new CryptographicException("Invalid quarantine chunk length.");
                await ReadExactlyAsync(input, cipher.AsMemory(0, length), cancellationToken);
                var tag = new byte[TagSize];
                await ReadExactlyAsync(input, tag, cancellationToken);
                aes.Decrypt(BuildNonce(noncePrefix, counter), cipher.AsSpan(0, length),
                    tag, plain.AsSpan(0, length), BuildAad(header, counter, length));
                hash.AppendData(plain, 0, length);
                await output.WriteAsync(plain.AsMemory(0, length), cancellationToken);
                total += length;
                counter++;
            }

            if (input.Position != input.Length) throw new CryptographicException("Unexpected trailing data in quarantine item.");
            var actualHash = Convert.ToHexString(hash.GetHashAndReset());
            if (!CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(actualHash), Convert.FromHexString(item.Sha256)))
                throw new CryptographicException("Restored file hash does not match quarantine metadata.");
            await output.FlushAsync(cancellationToken);
            output.Flush(flushToDisk: true);
            output.Close();
            File.Move(staging, destination);
        }
        catch
        {
            TryDelete(staging);
            throw;
        }
        finally
        {
            if (key is not null) CryptographicOperations.ZeroMemory(key);
        }
    }

    private static byte[] BuildHeader(long length, byte[] noncePrefix, byte[] wrappedKey)
    {
        var header = new byte[4 + 1 + 8 + NoncePrefixSize + 4 + wrappedKey.Length];
        Magic.CopyTo(header, 0);
        header[4] = Version;
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(5, 8), length);
        noncePrefix.CopyTo(header, 13);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(21, 4), wrappedKey.Length);
        wrappedKey.CopyTo(header, 25);
        return header;
    }

    private static byte[] BuildNonce(byte[] prefix, uint counter)
    {
        var nonce = new byte[12];
        prefix.CopyTo(nonce, 0);
        BinaryPrimitives.WriteUInt32BigEndian(nonce.AsSpan(8), counter);
        return nonce;
    }

    private static byte[] BuildAad(byte[] header, uint counter, int length)
    {
        var aad = new byte[header.Length + 8];
        header.CopyTo(aad, 0);
        BinaryPrimitives.WriteUInt32BigEndian(aad.AsSpan(header.Length), counter);
        BinaryPrimitives.WriteInt32LittleEndian(aad.AsSpan(header.Length + 4), length);
        return aad;
    }

    private static async Task ReadExactlyAsync(Stream stream, Memory<byte> buffer, CancellationToken token)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer[offset..], token);
            if (read == 0) throw new EndOfStreamException("Truncated quarantine container.");
            offset += read;
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { /* Preserve the original failure. */ }
    }
}

public sealed record QuarantineItem(
    string Id, string OriginalPath, string VaultPath, string Sha256, long Length, DateTimeOffset CreatedAtUtc);
