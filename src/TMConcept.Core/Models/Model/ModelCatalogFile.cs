namespace TMConcept.Core.Models;

/// <summary>An embedded catalog file of one provider.</summary>
public sealed class ModelCatalogFile : IModelCatalogFile
{
    /// <summary>Provider code.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>Date of the price table (ISO).</summary>
    public string PricedOn { get; set; } = string.Empty;

    /// <summary>Models.</summary>
    public List<CatalogModel> Models { get; set; } = [];

    /// <summary>
    /// How a model the user's key lists but this file does not describe is offered (plan 0.1.96); null: such models are not offered.
    /// </summary>
    public AccountModelTemplate? AccountModels { get; set; }
}
