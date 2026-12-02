using TMConcept.Core.Concepts;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The panel's lines (<see cref="IConceptDetailText"/>): the status words by their keys; a subclass counts the narration's words and length.
/// </summary>
public abstract class ConceptDetailTextBase(IAppText text) : IConceptDetailText
{
    /// <summary>The interface texts.</summary>
    protected IAppText Text { get; } = text;

    /// <inheritdoc />
    public abstract string Meta(Concept concept);

    /// <inheritdoc />
    public string Status(ConceptStatus? status) => status switch
    {
        ConceptStatus.New => Text["detail.status.new"],
        ConceptStatus.Approved => Text["detail.status.approved"],
        ConceptStatus.Queued => Text["detail.status.queued"],
        ConceptStatus.Produced => Text["detail.status.produced"],
        _ => string.Empty,
    };

    /// <inheritdoc />
    public string ReadOnlyNote(ConceptStatus? status) => status switch
    {
        ConceptStatus.Queued => Text["detail.queued"],
        ConceptStatus.Produced => Text["detail.produced"],
        _ => string.Empty,
    };
}
