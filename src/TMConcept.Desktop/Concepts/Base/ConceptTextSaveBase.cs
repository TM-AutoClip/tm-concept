using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The Save (<see cref="IConceptTextSave"/>): a new title or summary is told apart from a new text alone (they are written differently, the
/// meaning check's vectors are made from them); a subclass writes, shows and tells.
/// </summary>
public abstract class ConceptTextSaveBase : IConceptTextSave
{
    /// <inheritdoc />
    public Task<(string? Error, string Notice)> SaveAsync(ConceptCardViewModel card, string title, string summary, string content, Profile? profile,
        IReadOnlyCollection<string> wishes)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(wishes);
        var retitled = !string.Equals(title, card.Concept.Title, StringComparison.Ordinal) || !string.Equals(summary, card.Concept.Summary, StringComparison.Ordinal);
        return SaveAsync(card, title, summary, content, retitled, profile, wishes);
    }

    /// <summary>The save of <paramref name="card"/>'s texts; <paramref name="retitled"/>: the title or the summary changed.</summary>
    protected abstract Task<(string? Error, string Notice)> SaveAsync(ConceptCardViewModel card, string title, string summary, string content, bool retitled,
        Profile? profile, IReadOnlyCollection<string> wishes);
}
