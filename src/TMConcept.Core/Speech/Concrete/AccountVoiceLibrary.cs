using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;

namespace TMConcept.Core.Speech;

/// <summary>
/// The voices of the user's account at online providers (0.1.47, H4: ElevenLabs), next to the engine's fixed list. Nothing is read at the
/// start (the asynchronous rule): <see cref="AccountListLibraryBase{TItem, TResult}.LoadAsync"/> reads the saved lists from the database when
/// a voice picker is first shown, and <see cref="AccountListLibraryBase{TItem, TResult}.RefreshAsync"/> asks the provider again (when a key is
/// saved, when a picker shows the provider and the last read is older than <see cref="RefreshEvery"/>, and on "Refresh voices"). A read that
/// fails keeps what was there (the last saved list, or none: then only the fixed list is offered) and says so as a warning, which also
/// reaches the activity panel. The reading itself is the shared account list body (plan 0.1.96).
/// </summary>
public sealed class AccountVoiceLibrary(IAccountVoiceCache cache, IEnumerable<IAccountVoiceSource> sources, IApiKeyStore keys, TimeProvider clock,
    ILogger<AccountVoiceLibrary> logger) : AccountListLibraryBase<AccountVoice, AccountVoiceRefresh>(sources, keys, clock), IAccountVoiceLibrary
{
    /// <summary>How old the last read may be before a shown picker reads the account again by itself.</summary>
    public static readonly TimeSpan RefreshEvery = TimeSpan.FromMinutes(10);

    /// <summary>The account voices of <paramref name="provider"/> as last read (empty before <see cref="AccountListLibraryBase{TItem, TResult}.LoadAsync"/> or without a list).</summary>
    public IReadOnlyList<AccountVoice> Voices(string provider) => ListOf(provider);

    /// <summary>
    /// Whether a shown picker should read <paramref name="provider"/> again (never tried in this run, or longer ago than
    /// <see cref="RefreshEvery"/>).
    /// </summary>
    public bool IsDue(string provider) => TriedAt(provider) is not { } at || Clock.GetUtcNow() - at >= RefreshEvery;

    /// <inheritdoc />
    protected override Task<IReadOnlyList<AccountVoice>?> ReadSavedAsync(string provider, CancellationToken cancellationToken) =>
        cache.GetAsync(provider, cancellationToken);

    /// <inheritdoc />
    protected override Task SaveAsync(string provider, IReadOnlyList<AccountVoice> items, CancellationToken cancellationToken) =>
        cache.SaveAsync(provider, items, cancellationToken);

    /// <inheritdoc />
    /// <remarks>The voice pickers always keep the fixed voices: whether an account list stays is said by the warning (<see cref="LogFailed"/>).</remarks>
    protected override AccountVoiceRefresh Outcome(bool ok, int count, string code, bool kept) => new(ok, count, code);

    /// <inheritdoc />
    protected override void LogNoKey(string provider) =>
        logger.LogInformation("Account voices of {Provider}: no API key, only the fixed voices are offered", provider);

    /// <inheritdoc />
    protected override void LogFailed(string provider, string code, bool keptSaved) =>
        logger.LogWarning("The voices of the {Provider} account could not be read ({Code}); the fixed voices{Saved} are offered", provider, code,
            keptSaved ? " and the last saved list" : string.Empty);

    /// <inheritdoc />
    protected override void LogRead(string provider, int count) => logger.LogInformation("Account voices of {Provider} read: {Count}", provider, count);
}
