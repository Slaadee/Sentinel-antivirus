using System.Text;

namespace Sentinel.Core.Scanning;

public sealed record FileTypeInfo(
    string DetectedType,
    string? ExpectedType,
    bool ExtensionMismatch,
    string Description);

/// <summary>
/// Identifies common file formats from their contents, never trusting the extension alone.
/// This is a conservative first-pass identifier, not a complete format parser.
/// </summary>
public sealed class FileTypeIdentifier
{
    private static readonly (string Type, byte[] Magic, string Description)[] Signatures =
    [
        ("PE", [0x4D, 0x5A], "Windows executable or DLL"),
        ("ZIP", [0x50, 0x4B, 0x03, 0x04], "ZIP archive"),
        ("PNG", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], "PNG image"),
        ("JPEG", [0xFF, 0xD8, 0xFF], "JPEG image"),
        ("PDF", [0x25, 0x50, 0x44, 0x46], "PDF document"),
        ("GZIP", [0x1F, 0x8B], "GZip archive"),
        ("7Z", [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C], "7-Zip archive"),
        ("RAR", [0x52, 0x61, 0x72, 0x21, 0x1A, 0x07], "RAR archive")
    ];

    private static readonly Dictionary<string, string> ExtensionTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".exe"] = "PE", [".dll"] = "PE", [".scr"] = "PE", [".com"] = "PE",
        [".zip"] = "ZIP", [".png"] = "PNG", [".jpg"] = "JPEG", [".jpeg"] = "JPEG",
        [".pdf"] = "PDF", [".gz"] = "GZIP", [".7z"] = "7Z", [".rar"] = "RAR"
    };

    public async Task<FileTypeInfo> IdentifyAsync(
        string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var extension = Path.GetExtension(filePath);
        var expected = ExtensionTypes.GetValueOrDefault(extension);
        var prefix = new byte[8];

        await using var stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 4096, options: FileOptions.Asynchronous | FileOptions.SequentialScan);
        var count = await stream.ReadAsync(prefix.AsMemory(), cancellationToken);

        var match = Signatures.FirstOrDefault(signature =>
            count >= signature.Magic.Length &&
            prefix.AsSpan(0, signature.Magic.Length).SequenceEqual(signature.Magic));

        var detected = match.Type ?? "Unknown";
        var description = match.Description ?? "Unknown or unsupported file type";
        var mismatch = expected is not null && detected != "Unknown" &&
            !string.Equals(expected, detected, StringComparison.OrdinalIgnoreCase);

        return new FileTypeInfo(detected, expected, mismatch, description);
    }
}
