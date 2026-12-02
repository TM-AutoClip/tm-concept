namespace TMConcept.Storage.Keys;

/// <summary>
/// The key file's disk part: read when it exists, written atomically (to a temporary file next to it, then moved over it, so it is never
/// half written). The envelope's text form is the subclass's.
/// </summary>
public abstract class KeyFileBase : IKeyFile
{
    /// <inheritdoc />
    public KeyEnvelope? Read(string path) => File.Exists(path) ? Parse(File.ReadAllText(path)) : null;

    /// <inheritdoc />
    public void Write(string path, KeyEnvelope envelope)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, Format(envelope));
        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>The envelope of a key file's text; a damaged text throws <see cref="InvalidDataException"/>.</summary>
    protected abstract KeyEnvelope Parse(string text);

    /// <summary>The text of an envelope.</summary>
    protected abstract string Format(KeyEnvelope envelope);
}
