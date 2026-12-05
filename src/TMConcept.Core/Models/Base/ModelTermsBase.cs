using TMConcept.Core.Security;

namespace TMConcept.Core.Models;

/// <summary>The common part of the terms classes (<see cref="IModelTerms"/>): a model is under the terms its catalog entry names by code.</summary>
public abstract class ModelTermsBase : IModelTerms
{
    /// <inheritdoc />
    public abstract string Code { get; }

    /// <inheritdoc />
    public abstract PersonImageRule PersonImages { get; }

    /// <inheritdoc />
    public virtual bool AlsoPaid => false;

    /// <inheritdoc />
    public bool Covers(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return string.Equals(model.Terms, Code, StringComparison.Ordinal);
    }
}
