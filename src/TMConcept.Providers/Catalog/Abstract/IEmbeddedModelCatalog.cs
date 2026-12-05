using TMConcept.Core.Models;

namespace TMConcept.Providers.Catalog;

/// <summary>
/// The built-in catalog (the embedded provider files) under the merged catalog the app reads: what the repository's catalog update and the
/// merge need of it, so they take this role instead of the class (group audit "kod düzeni", 0.1.95).
/// </summary>
public interface IEmbeddedModelCatalog : IModelCatalog
{
    /// <summary>The models of the embedded files only, before any added by the repository's catalog.</summary>
    IReadOnlyList<CatalogModel> FileModels { get; }

    /// <summary>Adds the repository catalog's models that are not built in; returns how many were added.</summary>
    int AddModels(IReadOnlyList<CatalogModel> models);
}
