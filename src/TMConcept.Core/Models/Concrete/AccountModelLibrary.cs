using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>
/// The model lists of the user's keys at providers that list them (plan 0.1.96: NVIDIA's <c>GET /v1/models</c>). The saved lists are read
/// once at the start, after the database opened (<see cref="AccountListLibraryBase{TItem, TResult}.LoadAsync"/>), so a step that chose a
/// listed model finds it; a list is read again only when a key is saved and on "Refresh models". A read that fails keeps the last list and
/// says so as a warning. What the ids mean for the pickers (the built-in facts, the provider's template for the others) is the catalog's.
/// </summary>
public sealed class AccountModelLibrary(IAccountModelCache cache, IEnumerable<IAccountModelSource> sources, IApiKeyStore keys, TimeProvider clock,
    ILogger<AccountModelLibrary> logger) : AccountListLibraryBase<string, AccountModelRefresh>(sources, keys, clock), IAccountModelLibrary
{
    /// <inheritdoc />
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Lists => Snapshot();

    /// <inheritdoc />
    protected override Task<IReadOnlyList<string>?> ReadSavedAsync(string provider, CancellationToken cancellationToken) =>
        cache.GetAsync(provider, cancellationToken);

    /// <inheritdoc />
    protected override Task SaveAsync(string provider, IReadOnlyList<string> items, CancellationToken cancellationToken) =>
        cache.SaveAsync(provider, items, cancellationToken);

    /// <inheritdoc />
    protected override AccountModelRefresh Outcome(bool ok, int count, string code, bool kept) => new(ok, count, code, kept);

    /// <inheritdoc />
    protected override void LogNoKey(string provider) =>
        logger.LogInformation("Models of {Provider}: no API key, only the built-in models are offered", provider);

    /// <inheritdoc />
    protected override void LogFailed(string provider, string code, bool keptSaved) =>
        logger.LogWarning("The model list of {Provider} could not be read ({Code}); {Kept} offered", provider, code,
            keptSaved ? "the last list read is" : "only the built-in models are");

    /// <inheritdoc />
    protected override void LogRead(string provider, int count) => logger.LogInformation("Model list of {Provider} read: {Count} models", provider, count);
}
