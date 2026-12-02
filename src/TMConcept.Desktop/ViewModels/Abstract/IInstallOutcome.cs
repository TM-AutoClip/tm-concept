namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="InstallOutcome"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IInstallOutcome
{
    /// <summary>See <see cref="InstallOutcome.Ready"/>.</summary>
    bool Ready { get; }

    /// <summary>See <see cref="InstallOutcome.Reason"/>.</summary>
    string Reason { get; }

    /// <summary>See <see cref="InstallOutcome.Declined"/>.</summary>
    bool Declined { get; }
}
