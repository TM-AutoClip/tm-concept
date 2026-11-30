using System.Text;

namespace TMConcept.Core.ConceptTypes;

/// <summary>The concept types from DI, in their order (release 3).</summary>
public sealed class ConceptTypeCatalog : IConceptTypeCatalog
{
    /// <summary>Takes every type; ids must be unique and not empty (the empty id means "the model chooses").</summary>
    public ConceptTypeCatalog(IEnumerable<IConceptType> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        All = types.OrderBy(t => t.Order).ToList();
        if (All.Any(t => t.Id.Length == 0) || All.DistinctBy(t => t.Id, StringComparer.Ordinal).Count() != All.Count)
        {
            throw new ArgumentException("Concept type ids must be unique and not empty.", nameof(types));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<IConceptType> All { get; }

    /// <inheritdoc />
    public IConceptType? Find(string? id) =>
        string.IsNullOrWhiteSpace(id) ? null : All.FirstOrDefault(t => string.Equals(t.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <inheritdoc />
    public ConceptTypeGuide Guide(string? chosenId, string language)
    {
        var lines = new StringBuilder();
        foreach (var type in All)
        {
            lines.Append("\n- ").Append(type.Id).Append(": ").Append(type.Prompt(language));
        }

        var chosen = Find(chosenId);
        return new ConceptTypeGuide(lines.ToString(), chosen is null ? null : chosen.Id + ": " + chosen.Prompt(language), chosen?.Id ?? string.Empty);
    }
}
