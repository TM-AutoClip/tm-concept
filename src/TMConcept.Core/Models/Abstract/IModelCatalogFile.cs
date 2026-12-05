namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="ModelCatalogFile"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IModelCatalogFile
{
    /// <summary>Provider code.</summary>
    string Provider { get; }

    /// <summary>Date of the price table (ISO).</summary>
    string PricedOn { get; }

    /// <summary>Models.</summary>
    List<CatalogModel> Models { get; }

    /// <summary>See <see cref="ModelCatalogFile.AccountModels"/>.</summary>
    AccountModelTemplate? AccountModels { get; }
}
