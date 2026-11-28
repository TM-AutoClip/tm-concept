using TMConcept.Core.Endpoints;

namespace TMConcept.Core.Models;

/// <summary>
/// The one definition of "this model runs on this computer or a server of the user" (S1, 28 Nov 2026; before it was written three ways and
/// one of them was wrong: the time estimate compared a local server's provider with <see cref="ModelProviders.Endpoint"/>, but a local
/// server's models carry <c>endpoint:&lt;guid&gt;</c>, so the user's own Ollama / LM Studio counted as online). A pure test of the provider.
/// </summary>
public static class ModelLocality
{
    /// <summary>
    /// Whether <paramref name="provider"/> runs here: the app's own local models, its Ollama copy, or a local server the user added (it may be
    /// on another computer of the user, but it is the user's own server, not a paid API).
    /// </summary>
    public static bool RunsHere(string? provider) =>
        provider is ModelProviders.Local or ModelProviders.AppOllama || EndpointCodes.IsEndpoint(provider);

    /// <summary>Whether <paramref name="model"/> runs here (<see cref="RunsHere(string?)"/>).</summary>
    public static bool RunsHere(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return RunsHere(model.Provider);
    }
}
