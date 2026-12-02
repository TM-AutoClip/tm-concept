using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>
/// A model of an online provider (<see cref="ModelOrigin.Online"/>). A provider used through a sign-in (<see cref="IProviderSignIns"/>) comes
/// before its API keys (a reversible choice: signing out brings the key back into use) and needs no key row: the engine authorizes with the
/// sign-in itself and the label names it in the run. Otherwise, of several keys of the provider, the chosen one is used, else the one that
/// passed its test last, else the first; none = <see cref="MissingReason.Key"/>.
/// </summary>
public sealed class OnlineKeySource(IApiKeyStore keys, IProviderSignIns signIns) : OriginKeySourceBase
{
    /// <inheritdoc />
    public override ModelOrigin Origin => ModelOrigin.Online;

    /// <inheritdoc />
    public override async Task<ResolveOutcome> ResolveAsync(string step, StepModelChoice choice, CatalogModel model, StepOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(options);
        if (await signIns.SignedInAsync(model.Provider, cancellationToken).ConfigureAwait(false) is { } signIn)
        {
            return Ready(model, new ApiKey { Provider = model.Provider, Label = signIn.Label }, options.Effort);
        }

        var all = await keys.ListAsync(model.Provider, cancellationToken).ConfigureAwait(false);
        var key = all.FirstOrDefault(k => k.Id == choice.KeyId) ?? all.Where(k => k.LastOkAtUtc is not null).MaxBy(k => k.LastOkAtUtc) ?? all.FirstOrDefault();
        return key is null ? Missing(MissingReason.Key, $"There is no API key for '{model.Provider}'.") : Ready(model, key, options.Effort);
    }
}
