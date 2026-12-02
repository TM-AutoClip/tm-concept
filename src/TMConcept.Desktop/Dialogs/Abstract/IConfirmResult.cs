namespace TMConcept.Desktop.Dialogs;

/// <summary>The read side of <see cref="ConfirmResult"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IConfirmResult
{
    /// <summary>See <see cref="ConfirmResult.Confirmed"/>.</summary>
    bool Confirmed { get; }

    /// <summary>See <see cref="ConfirmResult.Checked"/>.</summary>
    bool Checked { get; }
}
