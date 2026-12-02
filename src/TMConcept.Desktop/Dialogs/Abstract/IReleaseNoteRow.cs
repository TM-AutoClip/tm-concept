namespace TMConcept.Desktop.Dialogs;

/// <summary>The read side of <see cref="ReleaseNoteRow"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IReleaseNoteRow
{
    /// <summary>See <see cref="ReleaseNoteRow.Header"/>.</summary>
    string Header { get; }

    /// <summary>See <see cref="ReleaseNoteRow.Notes"/>.</summary>
    string Notes { get; }
}
