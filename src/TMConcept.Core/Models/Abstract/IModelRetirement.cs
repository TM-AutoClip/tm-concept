namespace TMConcept.Core.Models;

/// <summary>
/// Whether a model was retired by its provider (plan 0.1.95): its <see cref="CatalogModel.RetiresOn"/> date has come, or the repository's
/// model catalog lists it as retired. A retired model is not offered in any list; a step whose saved model was retired says so and asks for
/// a new model (it is never switched silently).
/// </summary>
public interface IModelRetirement
{
    /// <summary>Whether <paramref name="model"/> is retired today.</summary>
    bool IsRetired(CatalogModel model);
}
