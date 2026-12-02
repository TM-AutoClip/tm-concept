using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>
/// A model of the app's own Ollama copy (<see cref="ModelOrigin.AppOllama"/>): no key, no token, no effort levels; its name is the label a
/// run keeps.
/// </summary>
public sealed class AppOllamaKeySource : OriginKeySourceBase
{
    /// <inheritdoc />
    public override ModelOrigin Origin => ModelOrigin.AppOllama;

    /// <inheritdoc />
    public override Task<ResolveOutcome> ResolveAsync(string step, StepModelChoice choice, CatalogModel model, StepOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Task.FromResult(Ready(model, new ApiKey { Provider = ModelProviders.AppOllama, Label = AppOllama.AppOllamaDefaults.Name }, string.Empty));
    }
}
