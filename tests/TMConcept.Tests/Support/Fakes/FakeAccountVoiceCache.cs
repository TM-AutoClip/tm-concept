using TMConcept.Core.Speech;

namespace TMConcept.Tests.Fakes;

/// <summary>Saved account voice lists in memory (none at first).</summary>
internal sealed class FakeAccountVoiceCache : IAccountVoiceCache
{
    private readonly Dictionary<string, IReadOnlyList<AccountVoice>> _lists = new(StringComparer.Ordinal);

    public Task<IReadOnlyList<AccountVoice>?> GetAsync(string provider, CancellationToken cancellationToken) =>
        Task.FromResult(_lists.TryGetValue(provider, out var list) ? list : null);

    public Task SaveAsync(string provider, IReadOnlyList<AccountVoice> voices, CancellationToken cancellationToken)
    {
        _lists[provider] = voices;
        return Task.CompletedTask;
    }
}
