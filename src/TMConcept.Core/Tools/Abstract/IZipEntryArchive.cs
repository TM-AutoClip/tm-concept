namespace TMConcept.Core.Tools;

/// <summary>The read side of <see cref="ZipEntryArchive"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IZipEntryArchive
{
    /// <summary>What it belongs to.</summary>
    ToolKind Tool { get; }

    /// <summary>The package version.</summary>
    string Version { get; }

    /// <summary>The package's address.</summary>
    Uri Url { get; }

    /// <summary>Where the entry's (compressed) data starts in the package.</summary>
    long DataOffset { get; }

    /// <summary>How many bytes it has in the package.</summary>
    long CompressedBytes { get; }

    /// <summary>Whether it is stored with deflate (false: stored as it is).</summary>
    bool Deflated { get; }

    /// <summary>The SHA-256 of the unpacked file.</summary>
    string Sha256 { get; }

    /// <summary>The file's name on disk.</summary>
    string FileName { get; }

    /// <summary>The unpacked file's size.</summary>
    long Bytes { get; }
}
