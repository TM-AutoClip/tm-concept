namespace TMConcept.Storage.Keys;

/// <summary>The key file on disk (0.1.83: a service, before a static class): read, and written atomically.</summary>
public interface IKeyFile
{
    /// <summary>The envelope in the file; null when there is no file; a damaged file throws <see cref="InvalidDataException"/>.</summary>
    KeyEnvelope? Read(string path);

    /// <summary>Writes the envelope through a temporary file that then replaces the file.</summary>
    void Write(string path, KeyEnvelope envelope);
}
