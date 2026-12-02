using Microsoft.Extensions.Logging;
using TMConcept.Core.Components;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Core.AppOllama;

/// <summary>The contract of <see cref="AppModelRegistry"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IAppModelRegistry
{
    /// <summary>Raised after the installed models changed; on any thread.</summary>
    event EventHandler? Changed;

    /// <summary>The catalog entries of the installed, complete models (read from the disk on the first use).</summary>
    IReadOnlyList<CatalogModel> Catalog { get; }

    /// <summary>
    /// What the pickers offer (0.1.24, the developer: "allow choosing a model that is not installed yet"): the installed models, then every
    /// model of <see cref="AppModelCatalog"/> that is not. A model that is not installed (nor the app's Ollama itself) is installed when a
    /// run that uses it starts, after the same confirmation as every download: its <see cref="CatalogModel.Requires"/> are the app's Ollama
    /// and the model.
    /// </summary>
    IReadOnlyList<CatalogModel> Offered { get; }

    /// <summary>The facts of the installed, complete models.</summary>
    IReadOnlyList<AppModelInfo> Installed { get; }

    /// <summary>The facts of <paramref name="tag"/>: the catalogue's, or (for a model the app does not offer) what the disk says; null when not installed.</summary>
    AppModelInfo? Info(string tag);

    /// <summary>A catalog entry by tag; null when not installed.</summary>
    CatalogModel? Find(string tag);

    /// <summary>Reads the models folder again; raises <see cref="Changed"/> when the installed models differ.</summary>
    void Refresh();
}
