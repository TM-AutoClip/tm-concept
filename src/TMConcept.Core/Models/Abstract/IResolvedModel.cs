using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="ResolvedModel"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResolvedModel
{
    /// <summary>See <see cref="ResolvedModel.Model"/>.</summary>
    CatalogModel Model { get; }

    /// <summary>See <see cref="ResolvedModel.Key"/>.</summary>
    ApiKey Key { get; }

    /// <summary>See <see cref="ResolvedModel.Effort"/>.</summary>
    string Effort { get; }
}
