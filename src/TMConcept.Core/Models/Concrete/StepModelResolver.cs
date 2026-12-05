using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;

namespace TMConcept.Core.Models;

/// <summary>
/// Finds the model and key of a step: a page's explicit choice when given, otherwise the profile's saved choice of the direction asked for
/// (the last one used on the page in that direction; plan 0.1.92). A paid model is never picked automatically: no choice means <see cref="MissingReason.Model"/> (or, for an optional step, "off"),
/// and no other model is ever put in place of the chosen one. The key comes from the source of the model's origin
/// (<see cref="IOriginKeySource"/>, code layout 3, 0.1.86: one class per origin instead of an if-chain here): a local model and a model of the
/// app's Ollama copy need none, a user-added local server's optional token comes with its endpoint (<see cref="IEndpointRegistry"/>), and an
/// online provider uses its sign-in (0.1.47, <see cref="IProviderSignIn"/>) before its API keys, of which the chosen one, else one that passed
/// its test. A model its provider retired (<see cref="IModelRetirement"/>, plan 0.1.95) is <see cref="MissingReason.Retired"/>: the step asks
/// for a new model.
/// </summary>
public sealed class StepModelResolver(IStepModelStore steps, IApiKeyStore keys, IModelCatalog catalog, IEnumerable<IProvider> providers,
    IEnumerable<IOriginKeySource> sources, IProviderSignIns signIns, TimeProvider clock, ILogger<StepModelResolver> logger, IModelRetirement retirement)
    : IStepModelResolver
{
    private readonly IReadOnlyList<IProvider> _providers = providers.ToList();
    private readonly IReadOnlyDictionary<ModelOrigin, IOriginKeySource> _sources = sources.ToDictionary(s => s.Origin);

    /// <inheritdoc />
    public async Task<StepModelChoice?> ChoiceAsync(string step, ChoiceScope? scope, CancellationToken cancellationToken) =>
        scope is { } kept ? await steps.GetAsync(step, kept, cancellationToken).ConfigureAwait(false) : null;

    /// <inheritdoc />
    public async Task<ResolvedModel> ResolveForAsync(string step, ChoiceScope? scope, CancellationToken cancellationToken) =>
        await ResolveAsync(step, await ChoiceAsync(step, scope, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<ResolvedModel?> ResolveOptionalAsync(string step, ChoiceScope? scope, CancellationToken cancellationToken)
    {
        var choice = await ChoiceAsync(step, scope, cancellationToken).ConfigureAwait(false);
        return IsOff(choice) ? null : await ResolveAsync(step, choice, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ResolvedModel> ResolveAsync(string step, StepModelChoice? choice, CancellationToken cancellationToken)
    {
        var outcome = await TryResolveAsync(step, choice, cancellationToken).ConfigureAwait(false);
        return outcome.Model ?? throw new ModelNotReadyException(outcome.Detail) { Step = step, Missing = outcome.Missing };
    }

    /// <inheritdoc />
    public async Task<ResolveOutcome> TryResolveAsync(string step, StepModelChoice? choice, CancellationToken cancellationToken)
    {
        if (IsOff(choice))
        {
            return new ResolveOutcome(null, MissingReason.Model, $"No model is chosen for the step '{step}'.");
        }

        // A built-in model the key's model list leaves out (plan 0.1.96) is still found and runs on purpose: the list may be older than the
        // account (it is read when a key is saved and on "Refresh models"). The picker shows the choice as unavailable with that reason; if the
        // provider refuses the model, the chat call marks it as out of reach for the key (no_access, AccessMarkingChatClientFactory) and the
        // next resolve says so.
        if (catalog.Find(choice!.Provider, choice.Model) is not { } model)
        {
            return new ResolveOutcome(null, MissingReason.Unknown, $"The model '{choice.Provider}/{choice.Model}' is not in the catalog.");
        }

        if (retirement.IsRetired(model))
        {
            // Never replaced on its own (plan 0.1.95): the picker shows the choice as removed and asks for a new model.
            return new ResolveOutcome(null, MissingReason.Retired, $"The model '{choice.Provider}/{choice.Model}' was retired by its provider.");
        }

        var options = Options(choice, out var damaged);
        if (damaged)
        {
            logger.LogWarning("The saved options of the step {Step} are damaged; the defaults are used", step);
        }

        // Every origin a catalog model can have has its source (the app's container registers one per origin; a missing one is a wiring
        // error that names the origin, never a silent fallback to another origin's rule).
        var source = _sources.TryGetValue(model.Origin, out var found)
            ? found
            : throw new InvalidOperationException($"No key source is registered for the model origin {model.Origin}.");
        return await source.ResolveAsync(step, choice, model, options, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// The key gate before a process starts: the online providers among <paramref name="models"/> (each once, in order) without a WORKING
    /// key. A key that passed its test counts; a provider with no free test (fal) counts with any key (checked at its first use); otherwise
    /// the provider's keys are tested now, newest first, with the free request (a passing one is marked and counts). No key, or only keys
    /// that fail (a wrong or expired key saved in 0.1.5, a restored one), = the provider is returned and the process must not start.
    /// </summary>
    public async Task<IReadOnlyList<string>> ProvidersWithoutWorkingKeyAsync(IEnumerable<CatalogModel> models, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(models);
        var missing = new List<string>();
        foreach (var provider in models.Where(m => NeedsKey(m.Provider)).Select(m => m.Provider).Distinct(StringComparer.Ordinal))
        {
            if (!await HasWorkingKeyAsync(provider, cancellationToken).ConfigureAwait(false))
            {
                missing.Add(provider);
            }
        }

        return missing;
    }

    /// <inheritdoc />
    public bool CanTest(string provider) => _providers.FirstOrDefault(p => p.Code == provider)?.CanTest ?? false;

    /// <summary>
    /// The online providers among <paramref name="models"/> that have no API key at all (each once, in order; no request is made): the note
    /// "a key is asked before the process starts". The gate itself is <see cref="ProvidersWithoutWorkingKeyAsync"/>.
    /// </summary>
    public async Task<IReadOnlyList<string>> ProvidersWithoutKeyAsync(IEnumerable<CatalogModel> models, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(models);
        var missing = new List<string>();
        foreach (var provider in models.Where(m => NeedsKey(m.Provider)).Select(m => m.Provider).Distinct(StringComparer.Ordinal))
        {
            if ((await keys.ListAsync(provider, cancellationToken).ConfigureAwait(false)).Count == 0
                && await signIns.SignedInAsync(provider, cancellationToken).ConfigureAwait(false) is null)
            {
                missing.Add(provider);
            }
        }

        return missing;
    }

    private async Task<bool> HasWorkingKeyAsync(string provider, CancellationToken cancellationToken)
    {
        if (await signIns.SignedInAsync(provider, cancellationToken).ConfigureAwait(false) is not null)
        {
            logger.LogInformation("Key gate: {Provider} is used through its sign-in", provider);
            return true;
        }

        var all = await keys.ListAsync(provider, cancellationToken).ConfigureAwait(false);
        if (all.Count == 0)
        {
            logger.LogWarning("Key gate: {Provider} has no API key", provider);
            return false;
        }

        if (all.Any(k => k.LastOkAtUtc is not null))
        {
            return true;
        }

        if (_providers.FirstOrDefault(p => p.Code == provider) is not { CanTest: true } tester)
        {
            logger.LogInformation("Key gate: {Provider} has no free key test; its key is checked at its first use", provider);
            return true;
        }

        foreach (var key in all.OrderByDescending(k => k.CreatedAtUtc))
        {
            var result = await tester.TestAsync(key.Secret, cancellationToken).ConfigureAwait(false);
            if (result.Ok)
            {
                if (result.Code == "ok")
                {
                    await keys.MarkOkAsync(key.Id, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);
                }

                logger.LogInformation("Key gate: a saved key of {Provider} passed its test", provider);
                return true;
            }

            logger.LogWarning("Key gate: a saved key of {Provider} failed its test ({Code})", provider, result.Code);
        }

        return false;
    }

    /// <summary>
    /// Whether models of <paramref name="provider"/> need an API key (not the app's own local models, not its own Ollama copy's, not a local
    /// server's).
    /// </summary>
    public static bool NeedsKey(string provider) => !new ProviderCode(provider).RunsHere;

    /// <summary>Whether a choice means "no model": none saved, an empty model, or an explicit off.</summary>
    public static bool IsOff(StepModelChoice? choice) => choice is null || new ProviderCode(choice.Provider).Origin == ModelOrigin.Off || choice.Model.Length == 0;

    /// <summary>The options of a choice (defaults when the JSON is empty or damaged, or there is no choice).</summary>
    public static StepOptions Options(StepModelChoice? choice) => choice is null ? new StepOptions() : Options(choice, out _);

    /// <summary>The options of a choice; <paramref name="damaged"/> says the stored JSON could not be read (the defaults are returned).</summary>
    public static StepOptions Options(StepModelChoice choice, out bool damaged)
    {
        ArgumentNullException.ThrowIfNull(choice);
        damaged = false;
        if (string.IsNullOrWhiteSpace(choice.OptionsJson))
        {
            return new StepOptions();
        }

        try
        {
            return JsonSerializer.Deserialize(choice.OptionsJson, Render.CoreJsonContext.Default.StepOptions) ?? new StepOptions();
        }
        catch (JsonException)
        {
            damaged = true;
            return new StepOptions();
        }
    }

    /// <summary>Options as JSON.</summary>
    public static string OptionsJson(StepOptions options) => JsonSerializer.Serialize(options, Render.CoreJsonContext.Default.StepOptions);
}
