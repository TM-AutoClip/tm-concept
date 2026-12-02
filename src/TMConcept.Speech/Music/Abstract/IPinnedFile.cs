namespace TMConcept.Speech.Music;

/// <summary>A file pinned by its SHA-256 and size.</summary>
public interface IPinnedFile
{
    /// <summary>Its path.</summary>
    string Path { get; }

    /// <summary>Its SHA-256.</summary>
    string Sha256 { get; }

    /// <summary>Its size.</summary>
    long Bytes { get; }
}
