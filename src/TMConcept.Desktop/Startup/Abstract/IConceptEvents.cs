using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.Startup;

/// <summary>What <see cref="ConceptEvents"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IConceptEvents
{
    /// <summary>A concept changed; the sender is the page (or step) that changed it, the board for a write it only heard of.</summary>
    event EventHandler<ConceptChange>? Changed;

    /// <summary>
    /// A store wrote settings (keys, models, a profile, the user's voices, the app settings). The sender is the store; raised on the thread
    /// of the write (usually the thread pool), so a handler only marks what it keeps as stale.
    /// </summary>
    event EventHandler? SettingsChanged;
}
