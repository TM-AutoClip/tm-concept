namespace TMConcept.Core.Models;

/// <summary>
/// Where a model runs, read once from its provider code (S3, 28 Nov 2026, B10 of the code layout report: before, 63 places compared the
/// provider text with <see cref="ModelProviders"/> and "runs here" was written three ways). The provider text stays only at the boundary
/// (catalog files, the database, the chat transports); the app's decisions use this value (<see cref="CatalogModel.Origin"/>). The values are
/// in the model pickers' usual order (local, the app's Ollama, the user's servers, online), so a list sorts by the value itself.
/// </summary>
public enum ModelOrigin
{
    /// <summary>A model this app installs and runs itself (<see cref="ModelProviders.Local"/>: voices, image and music models, embedding): free, no key.</summary>
    Local = 0,

    /// <summary>A model of the app's own Ollama copy (<see cref="ModelProviders.AppOllama"/>): free, no key.</summary>
    AppOllama = 1,

    /// <summary>A model of a local server the user added (<c>endpoint:&lt;id&gt;</c>): the user's own server, free, no key.</summary>
    Endpoint = 2,

    /// <summary>An online provider's API (paid, needs a key).</summary>
    Online = 3,

    /// <summary>An optional step turned off (<see cref="ModelProviders.Off"/>); never a catalog model.</summary>
    Off = 4,
}
