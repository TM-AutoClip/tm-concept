using System.Text;

namespace TMConcept.Documents.Extractors;

/// <summary>
/// Decodes a text file's bytes: a UTF-8, UTF-16 LE or UTF-16 BE byte order mark wins; then strict UTF-8; otherwise the Windows "ANSI" page
/// (<see cref="LegacyEncodings.DecodeAnsi"/>: Turkish pages of older editors are windows-1254).
/// </summary>
public sealed class TextFileReader : TextFileReaderBase
{
    /// <inheritdoc />
    public override string Decode(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }

        if (bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]))
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }

        if (bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]))
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }

        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return LegacyEncodings.DecodeAnsi(bytes);
        }
    }
}
