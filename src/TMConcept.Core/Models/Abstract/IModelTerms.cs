using TMConcept.Core.Security;

namespace TMConcept.Core.Models;

/// <summary>
/// What a provider's terms for some of its models mean for the app (plan 0.1.95): one class per terms code of the catalog
/// (<see cref="CatalogModel.Terms"/>, e.g. <c>nvidia-trial</c>); a new kind of terms = a new class, nothing else changes.
/// </summary>
public interface IModelTerms
{
    /// <summary>The code the catalog writes in <see cref="CatalogModel.Terms"/>.</summary>
    string Code { get; }

    /// <summary>What may happen to a person photo sent to a model under these terms.</summary>
    PersonImageRule PersonImages { get; }

    /// <summary>Whether <paramref name="model"/> is under these terms.</summary>
    bool Covers(CatalogModel model);
}
