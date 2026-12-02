namespace TMConcept.Documents.Extractors;

/// <summary>The disk part of reading a text file: its bytes are read whole and decoded by the subclass.</summary>
public abstract class TextFileReaderBase : ITextFileReader
{
    /// <inheritdoc />
    public string Read(string file) => Decode(File.ReadAllBytes(file));

    /// <inheritdoc />
    public abstract string Decode(byte[] bytes);
}
