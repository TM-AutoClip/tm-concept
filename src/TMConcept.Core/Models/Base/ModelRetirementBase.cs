using System.Globalization;

namespace TMConcept.Core.Models;

/// <summary>
/// The date part of <see cref="IModelRetirement"/>: a model whose <see cref="CatalogModel.RetiresOn"/> (<c>yyyy-MM-dd</c>) is today or
/// earlier (UTC) is retired; a subclass adds the models a list names.
/// </summary>
public abstract class ModelRetirementBase(TimeProvider clock) : IModelRetirement
{
    /// <inheritdoc />
    public bool IsRetired(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Passed(model.RetiresOn) || Listed(model);
    }

    /// <summary>Whether a list names <paramref name="model"/> as retired.</summary>
    protected abstract bool Listed(CatalogModel model);

    private bool Passed(string retiresOn) =>
        DateOnly.TryParseExact(retiresOn, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
        && DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime) >= day;
}
