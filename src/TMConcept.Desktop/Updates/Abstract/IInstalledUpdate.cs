namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="InstalledUpdate"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IInstalledUpdate
{
    /// <summary>See <see cref="InstalledUpdate.Version"/>.</summary>
    string Version { get; }

    /// <summary>See <see cref="InstalledUpdate.Full"/>.</summary>
    InstalledUpdateFile Full { get; }

    /// <summary>See <see cref="InstalledUpdate.Deltas"/>.</summary>
    IReadOnlyList<InstalledUpdateFile> Deltas { get; }

    /// <summary>See <see cref="InstalledUpdate.Handle"/>.</summary>
    object? Handle { get; }

    /// <summary>See <see cref="InstalledUpdate.Files"/>.</summary>
    IReadOnlyList<InstalledUpdateFile> Files { get; }

    /// <summary>See <see cref="InstalledUpdate.DownloadBytes"/>.</summary>
    long DownloadBytes { get; }
}
