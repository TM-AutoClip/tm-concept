using TMConcept.Core.Settings;

namespace TMConcept.Desktop.Startup;

/// <summary>
/// Raised when concepts change status, so every page that lists concepts reloads (one source of truth: the concept table; a page that is
/// not shown only marks itself stale and reads when it is shown again, 0.1.80 B3a); and when settings changed (0.1.40), so a page that keeps
/// what it read from them (the concepts page's model bar) reads them again. Since 0.1.80 (B6a) settings count as changed only when a store
/// wrote them (<see cref="ISettingsWriteNotice"/>), not whenever the user leaves a settings page.
/// </summary>
public sealed class ConceptEvents
{
    /// <summary>Listens to the stores' writes of settings.</summary>
    public ConceptEvents(ISettingsWriteNotice writes)
    {
        ArgumentNullException.ThrowIfNull(writes);
        writes.Written += (store, _) => SettingsChanged?.Invoke(store, EventArgs.Empty);
    }

    /// <summary>Concepts changed; the sender is the page that changed them.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// A store wrote settings (keys, models, a profile, the user's voices, the app settings). The sender is the store; raised on the thread
    /// of the write (usually the thread pool), so a handler only marks what it keeps as stale.
    /// </summary>
    public event EventHandler? SettingsChanged;

    /// <summary>Raises <see cref="Changed"/>.</summary>
    public void Raise(object sender) => Changed?.Invoke(sender, EventArgs.Empty);
}
