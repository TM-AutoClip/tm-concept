namespace TMConcept.Documents.Extractors;

/// <summary>
/// Reads a text file whose encoding is not declared (0.1.83: a service, before a static class): a byte order mark wins, then strict UTF-8,
/// otherwise the Windows "ANSI" page of the text.
/// </summary>
public interface ITextFileReader
{
    /// <summary>The text of <paramref name="file"/>.</summary>
    string Read(string file);

    /// <summary>The text of <paramref name="bytes"/>.</summary>
    string Decode(byte[] bytes);
}
