using TMConcept.Core.Keys;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// The app's own <see cref="IKeySavedFollowUp"/> with the background work of every save kept, so a test awaits it before it asserts and
/// before its harness (and database) is disposed.
/// </summary>
internal sealed class RecordingKeySavedFollowUp(AccountListFollowUp inner) : IKeySavedFollowUp
{
    private readonly List<Task> _work = [];

    /// <summary>The providers saved, in order.</summary>
    public List<string> Saves { get; } = [];

    public Task Saved(string provider)
    {
        Saves.Add(provider);
        var work = inner.Saved(provider);
        _work.Add(work);
        return work;
    }

    /// <summary>Waits for the background work of every save so far.</summary>
    public Task SettledAsync() => Task.WhenAll(_work);
}
