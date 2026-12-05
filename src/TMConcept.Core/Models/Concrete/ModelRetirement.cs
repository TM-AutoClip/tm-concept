namespace TMConcept.Core.Models;

/// <summary>
/// The app's <see cref="IRetiredModelList"/>: the retirement date of the catalog, and the retired list of the repository's model catalog
/// (replaced in one step when the kept copy is applied at start).
/// </summary>
public sealed class ModelRetirement(TimeProvider clock) : ModelRetirementBase(clock), IRetiredModelList
{
    private volatile IReadOnlySet<string> _listed = new HashSet<string>(StringComparer.Ordinal);

    /// <inheritdoc />
    public void Replace(IReadOnlyCollection<string> modelKeys)
    {
        ArgumentNullException.ThrowIfNull(modelKeys);
        _listed = new HashSet<string>(modelKeys, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    protected override bool Listed(CatalogModel model) => _listed.Contains(ModelBase.KeyOf(model));
}
