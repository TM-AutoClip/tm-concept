namespace TMConcept.Core.Models;

/// <summary><see cref="IModelTermsCatalog"/> over the registered terms classes; two classes with one code are refused (a wiring error).</summary>
public sealed class ModelTermsCatalog : IModelTermsCatalog
{
    private readonly IReadOnlyList<IModelTerms> _terms;

    /// <summary>Over <paramref name="terms"/>.</summary>
    public ModelTermsCatalog(IEnumerable<IModelTerms> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        _terms = terms.ToList();
        if (_terms.GroupBy(t => t.Code, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } twice)
        {
            throw new InvalidOperationException($"Two terms classes have the code '{twice.Key}'.");
        }
    }

    /// <inheritdoc />
    public IModelTerms? Of(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return _terms.FirstOrDefault(t => t.Covers(model));
    }

    /// <inheritdoc />
    public bool Knows(string code) => _terms.Any(t => string.Equals(t.Code, code, StringComparison.Ordinal));
}
