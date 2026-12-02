namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="VersionNotes"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IVersionNotes
{
    /// <summary>See <see cref="VersionNotes.Version"/>.</summary>
    AppVersion Version { get; }

    /// <summary>See <see cref="VersionNotes.Body"/>.</summary>
    string Body { get; }

    /// <summary>See <see cref="VersionNotes.PublishedAt"/>.</summary>
    DateTimeOffset? PublishedAt { get; }
}
