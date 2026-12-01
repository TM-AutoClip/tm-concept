namespace TMConcept.Core.Settings;

/// <summary>
/// Tells that a store wrote settings that pages read once and keep (0.1.80, B6a; the concepts page's model bar): API keys, the steps'
/// models, profiles, the user's own voices and the app settings. Leaving a settings page tells nothing by itself any more: only a write
/// does, so coming back after only looking reads nothing again.
/// </summary>
public interface ISettingsWriteNotice
{
    /// <summary>A store wrote (raised on the thread of the write, usually the thread pool; the sender is the store).</summary>
    event EventHandler? Written;

    /// <summary>Called by a store after its write ended without an error.</summary>
    void Wrote(object store);
}
