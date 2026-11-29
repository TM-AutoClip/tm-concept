using TMConcept.Core.Endpoints;

namespace TMConcept.Core.Models;

/// <summary>
/// The one reading of a provider code as a <see cref="ModelOrigin"/> (S3, B10; S1 had already made "runs here" one definition, this makes
/// every other provider question one value too). A pure conversion at the boundary between the stored text and the app's decisions.
/// </summary>
public static class ModelOrigins
{
    /// <summary>The origin of <paramref name="provider"/>; anything that is not one of the app's own codes is an online provider.</summary>
    public static ModelOrigin Of(string? provider) => provider switch
    {
        ModelProviders.Local => ModelOrigin.Local,
        ModelProviders.AppOllama => ModelOrigin.AppOllama,
        ModelProviders.Off => ModelOrigin.Off,
        _ when EndpointCodes.IsEndpoint(provider) => ModelOrigin.Endpoint,
        _ => ModelOrigin.Online,
    };

    /// <summary>
    /// Whether a model of <paramref name="origin"/> runs here: the app's own local models, its Ollama copy, or a local server the user added (it
    /// may be on another computer of the user, but it is the user's own server, not a paid API). Free and without a key.
    /// </summary>
    public static bool RunsHere(this ModelOrigin origin) => origin is ModelOrigin.Local or ModelOrigin.AppOllama or ModelOrigin.Endpoint;

    /// <summary>The catalog model's origin and "runs here", read from its provider (the model itself stays plain data).</summary>
    extension(CatalogModel model)
    {
        /// <summary>Where the model runs, read from <see cref="CatalogModel.Provider"/> (S3, B10): decisions use this, never the provider text.</summary>
        public ModelOrigin Origin => Of(model.Provider);

        /// <summary>The model runs on this computer or a server of the user (free, no key).</summary>
        public bool RunsHere => Of(model.Provider).RunsHere();
    }
}
