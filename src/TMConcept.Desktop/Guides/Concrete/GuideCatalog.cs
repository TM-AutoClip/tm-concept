namespace TMConcept.Desktop.Guides;

/// <summary>
/// <see cref="IGuideCatalog"/> over every registered <see cref="IGuideSteps"/> (plan 0.1.98). Two guides for one provider are a wiring error,
/// found when the catalog is made.
/// </summary>
public sealed class GuideCatalog : IGuideCatalog
{
    private readonly Dictionary<string, IGuideSteps> _byProvider;

    /// <summary>Creates the catalog of <paramref name="guides"/>.</summary>
    public GuideCatalog(IEnumerable<IGuideSteps> guides)
    {
        ArgumentNullException.ThrowIfNull(guides);
        All = [.. guides];
        _byProvider = new Dictionary<string, IGuideSteps>(StringComparer.Ordinal);
        foreach (var guide in All)
        {
            if (!_byProvider.TryAdd(guide.Provider, guide))
            {
                throw new InvalidOperationException($"Two step-by-step guides are registered for '{guide.Provider}'.");
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<IGuideSteps> All { get; }

    /// <inheritdoc />
    public IGuideSteps? For(string? provider) => provider is not null && _byProvider.TryGetValue(provider, out var guide) ? guide : null;
}
