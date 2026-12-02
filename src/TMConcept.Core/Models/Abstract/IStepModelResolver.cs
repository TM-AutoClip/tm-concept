namespace TMConcept.Core.Models;

/// <summary>
/// Finds the model and key of a step (<see cref="StepModelResolver"/>; code layout 3, 0.1.86: reached through this contract). A page's explicit
/// choice when given, otherwise the profile's saved choice. A paid model is never picked automatically and no model is ever put in place of
/// the chosen one: no choice, an unknown model or a missing key is a <see cref="MissingReason"/>.
/// </summary>
public interface IStepModelResolver
{
    /// <summary>The profile's saved choice of a step (also an explicit "off"); null = none, or no profile.</summary>
    Task<StepModelChoice?> ChoiceAsync(string step, Guid? profileId, CancellationToken cancellationToken);

    /// <summary>
    /// Resolves a choice (a page's own one, or a saved one) without throwing: the model with its key, or why it is not ready (none or "off" =
    /// <see cref="MissingReason.Model"/>, not in the catalog or its server deleted = <see cref="MissingReason.Unknown"/>, no key =
    /// <see cref="MissingReason.Key"/>). The key comes from the source of the model's origin (<see cref="IOriginKeySource"/>).
    /// </summary>
    Task<ResolveOutcome> TryResolveAsync(string step, StepModelChoice? choice, CancellationToken cancellationToken);

    /// <summary>Resolves the step for a profile (its saved choice); not ready = <see cref="ModelNotReadyException"/>.</summary>
    Task<ResolvedModel> ResolveForAsync(string step, Guid? profileId, CancellationToken cancellationToken);

    /// <summary>An optional step for a profile: null when it is off or not set; a set model that is not ready still throws.</summary>
    Task<ResolvedModel?> ResolveOptionalAsync(string step, Guid? profileId, CancellationToken cancellationToken);

    /// <summary>Resolves a choice (a page's own one, or a saved one); not ready = <see cref="ModelNotReadyException"/> with its reason.</summary>
    Task<ResolvedModel> ResolveAsync(string step, StepModelChoice? choice, CancellationToken cancellationToken);

    /// <summary>
    /// The key gate before a process starts: the online providers among <paramref name="models"/> (each once, in order) without a WORKING
    /// key (see <see cref="StepModelResolver.ProvidersWithoutWorkingKeyAsync"/>).
    /// </summary>
    Task<IReadOnlyList<string>> ProvidersWithoutWorkingKeyAsync(IEnumerable<CatalogModel> models, CancellationToken cancellationToken);

    /// <summary>Whether the provider has a free key test (false: its keys are saved untested and checked at their first use).</summary>
    bool CanTest(string provider);

    /// <summary>The online providers among <paramref name="models"/> that have no API key at all (each once, in order; no request is made).</summary>
    Task<IReadOnlyList<string>> ProvidersWithoutKeyAsync(IEnumerable<CatalogModel> models, CancellationToken cancellationToken);
}
