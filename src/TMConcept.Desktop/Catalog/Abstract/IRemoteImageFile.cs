namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="RemoteImageFile"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRemoteImageFile
{
    /// <summary>See <see cref="RemoteImageFile.Role"/>.</summary>
    string Role { get; }

    /// <summary>See <see cref="RemoteImageFile.Host"/>.</summary>
    string Host { get; }

    /// <summary>See <see cref="RemoteImageFile.Repository"/>.</summary>
    string Repository { get; }

    /// <summary>See <see cref="RemoteImageFile.Commit"/>.</summary>
    string Commit { get; }

    /// <summary>See <see cref="RemoteImageFile.Path"/>.</summary>
    string Path { get; }

    /// <summary>See <see cref="RemoteImageFile.Sha256"/>.</summary>
    string Sha256 { get; }

    /// <summary>See <see cref="RemoteImageFile.Bytes"/>.</summary>
    long Bytes { get; }
}
