namespace TMConcept.Core.Keys;

/// <summary>
/// An online provider that lists items of the user's account with a key (plan 0.1.96: shared by the account voices and the account models,
/// so <see cref="AccountListLibraryBase{TItem, TResult}"/> finds and reads the sources once for every kind of list).
/// </summary>
/// <typeparam name="TItem">One item of the list (a voice, a model id).</typeparam>
public interface IAccountListSource<TItem>
{
    /// <summary>Provider code ("elevenlabs", "nvidia").</summary>
    string Provider { get; }

    /// <summary>Reads every item the key's account lists (all pages). A failure throws <see cref="Providers.ProviderException"/>.</summary>
    Task<IReadOnlyList<TItem>> FetchAsync(ApiKey key, CancellationToken cancellationToken);
}
