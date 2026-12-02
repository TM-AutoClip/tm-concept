namespace TMConcept.Core.Models;

/// <summary>
/// The key of a step's model for one <see cref="ModelOrigin"/> (code layout 3, 0.1.86: one class per origin instead of the resolver's
/// if-chain on the origin). The resolver picks the source of the model's origin; every origin a catalog model can have has exactly one.
/// </summary>
public interface IOriginKeySource
{
    /// <summary>The origin this source serves.</summary>
    ModelOrigin Origin { get; }

    /// <summary>
    /// The key to call <paramref name="model"/> with for <paramref name="step"/> (<paramref name="choice"/> may name a key), or the reason there
    /// is none. <paramref name="options"/> are the choice's own options (their effort level, where the origin has effort levels).
    /// </summary>
    Task<ResolveOutcome> ResolveAsync(string step, StepModelChoice choice, CatalogModel model, StepOptions options, CancellationToken cancellationToken);
}
