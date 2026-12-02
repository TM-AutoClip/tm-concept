namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="InstalledUpdateFile"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IInstalledUpdateFile
{
    /// <summary>See <see cref="InstalledUpdateFile.FileName"/>.</summary>
    string FileName { get; }

    /// <summary>See <see cref="InstalledUpdateFile.Version"/>.</summary>
    string Version { get; }

    /// <summary>See <see cref="InstalledUpdateFile.Sha256"/>.</summary>
    string Sha256 { get; }

    /// <summary>See <see cref="InstalledUpdateFile.Size"/>.</summary>
    long Size { get; }
}
