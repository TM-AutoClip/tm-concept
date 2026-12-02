using TMConcept.Core.Endpoints;

namespace TMConcept.Core.Models;

/// <summary>
/// The one reading of a provider code as a <see cref="ModelOrigin"/> (S3, B10; S1 had already made "runs here" one definition, this makes
/// every other provider question one value too). A pure conversion at the boundary between the stored text and the app's decisions; code
/// layout 3 (0.1.86) made it a value of its own instead of the static class <c>ModelOrigins</c>, so no static helper carries the decision:
/// <c>new ProviderCode(provider).Origin</c>, and a catalog model answers <see cref="CatalogModel.Origin"/> through it.
/// </summary>
public readonly record struct ProviderCode(string? Code) : IProviderCode
{
    /// <summary>The origin of the code; anything that is not one of the app's own codes is an online provider.</summary>
    public ModelOrigin Origin => Code switch
    {
        ModelProviders.Local => ModelOrigin.Local,
        ModelProviders.AppOllama => ModelOrigin.AppOllama,
        ModelProviders.Off => ModelOrigin.Off,
        _ when EndpointCodes.IsEndpoint(Code) => ModelOrigin.Endpoint,
        _ => ModelOrigin.Online,
    };

    /// <inheritdoc />
    public bool RunsHere => Origin is ModelOrigin.Local or ModelOrigin.AppOllama or ModelOrigin.Endpoint;
}
