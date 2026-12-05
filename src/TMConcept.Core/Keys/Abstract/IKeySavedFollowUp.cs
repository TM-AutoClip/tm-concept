namespace TMConcept.Core.Keys;

/// <summary>
/// What happens after a key was saved (plan 0.1.96; the key page and the key window both save keys): the lists read from the account of that
/// provider (its voices, its models) are read again in the background, so the page or the window does not wait.
/// </summary>
public interface IKeySavedFollowUp
{
    /// <summary>
    /// Starts the background work for a key of <paramref name="provider"/> that was just saved and returns at once with that work (the page
    /// and the window do not wait for it; it never fails, a failure is logged).
    /// </summary>
    Task Saved(string provider);
}
