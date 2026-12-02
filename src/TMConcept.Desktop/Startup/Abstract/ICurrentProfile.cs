using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.Startup;

/// <summary>
/// The profile every page is filtered by, and whether work for it runs (code layout 4, 0.1.87: the part of the running app's state that pages
/// read about the selected profile; <see cref="ISettingsAccess"/> is the other part, <see cref="IAppSession"/> both with the start's load).
/// </summary>
public interface ICurrentProfile
{
    /// <summary>The selected profile; <c>null</c> when there is none yet.</summary>
    Profile? Profile { get; }

    /// <summary>Whether a page runs work for the selected profile (set by the main window); the profile cannot be switched or deleted then.</summary>
    bool WorkRunning { get; set; }

    /// <summary>Raised after the selected profile changed (or was edited).</summary>
    event EventHandler? ProfileChanged;

    /// <summary>A page needs a profile and has none: the main window opens the profile page with a new profile.</summary>
    event EventHandler? ProfileWanted;

    /// <summary>
    /// Asks for a profile (an action that needs one was pressed without any; the action said why on its own status line and in the
    /// activity panel). The buttons stay on without a profile so that a press can say this; 0.1.15 ignored the press.
    /// </summary>
    void AskForProfile();

    /// <summary>Selects a profile (or none) and remembers it.</summary>
    Task SelectProfileAsync(Profile? profile, CancellationToken cancellationToken);
}
