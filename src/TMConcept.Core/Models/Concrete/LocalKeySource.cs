using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>A model the app installs and runs itself (<see cref="ModelOrigin.Local"/>): no key; the choice's effort level is kept.</summary>
public sealed class LocalKeySource : OriginKeySourceBase
{
    /// <inheritdoc />
    public override ModelOrigin Origin => ModelOrigin.Local;

    /// <inheritdoc />
    public override Task<ResolveOutcome> ResolveAsync(string step, StepModelChoice choice, CatalogModel model, StepOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(options);
        return Task.FromResult(Ready(model, new ApiKey { Provider = ModelProviders.Local, Label = ModelProviders.Local }, options.Effort));
    }
}
