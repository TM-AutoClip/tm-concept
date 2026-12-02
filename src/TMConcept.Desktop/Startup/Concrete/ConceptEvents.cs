using Avalonia.Threading;
using TMConcept.Core.Concepts;
using TMConcept.Core.Settings;

namespace TMConcept.Desktop.Startup;

/// <summary>
/// Raised when a concept changed on the concept board (0.1.82, B3b: one change per concept, <see cref="ConceptChange"/>, with the page
/// that made it as the sender; a page listens only to the statuses it lists and, when it is not shown, only marks itself stale, 0.1.80
/// B3a), always on the window's thread (a write the board heard of comes on the thread pool); and when settings changed (0.1.40), so a page
/// that keeps what it read from them (the concepts page's model bar) reads them again. Since 0.1.80 (B6a) settings count as changed only
/// when a store wrote them (<see cref="ISettingsWriteNotice"/>), not whenever the user leaves a settings page.
/// </summary>
public sealed class ConceptEvents : IConceptEvents
{
    /// <summary>Listens to the stores' writes of settings and to the concept board.</summary>
    public ConceptEvents(ISettingsWriteNotice writes, IConceptBoard board)
    {
        ArgumentNullException.ThrowIfNull(writes);
        ArgumentNullException.ThrowIfNull(board);
        writes.Written += (store, _) => SettingsChanged?.Invoke(store, EventArgs.Empty);
        board.Changed += (sender, change) =>
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                Changed?.Invoke(sender, change);
            }
            else
            {
                Dispatcher.UIThread.Post(() => Changed?.Invoke(sender, change));
            }
        };
    }

    /// <summary>A concept changed; the sender is the page (or step) that changed it, the board for a write it only heard of.</summary>
    public event EventHandler<ConceptChange>? Changed;

    /// <summary>
    /// A store wrote settings (keys, models, a profile, the user's voices, the app settings). The sender is the store; raised on the thread
    /// of the write (usually the thread pool), so a handler only marks what it keeps as stale.
    /// </summary>
    public event EventHandler? SettingsChanged;
}
