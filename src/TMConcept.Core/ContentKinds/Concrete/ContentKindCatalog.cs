namespace TMConcept.Core.ContentKinds;

/// <summary>The content kinds from DI (0.1.72), in their order; the inferred kind is the fallback of every id without a kind.</summary>
public sealed class ContentKindCatalog : IContentKindCatalog
{
    private readonly IContentKind _inferred;

    /// <summary>Takes every kind; the inferred one (empty id) is required.</summary>
    public ContentKindCatalog(IEnumerable<IContentKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        All = kinds.OrderBy(k => k.Order).ToList();
        _inferred = All.FirstOrDefault(k => k.Id.Length == 0) ?? throw new ArgumentException("The inferred content kind is not registered.", nameof(kinds));
    }

    /// <inheritdoc />
    public IReadOnlyList<IContentKind> All { get; }

    /// <inheritdoc />
    public IContentKind Of(string? id) =>
        string.IsNullOrWhiteSpace(id) ? _inferred : All.FirstOrDefault(k => string.Equals(k.Id, id.Trim(), StringComparison.Ordinal)) ?? _inferred;
}
