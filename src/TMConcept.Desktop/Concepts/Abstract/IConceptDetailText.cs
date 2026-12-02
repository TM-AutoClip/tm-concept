using TMConcept.Core.Concepts;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The lines of the concept detail panel about the shown concept (big classes 2: a part of <see cref="ConceptDetailViewModel"/>), in the
/// interface language: its words, length and date, its status, and where a read-only one is changed.
/// </summary>
public interface IConceptDetailText
{
    /// <summary>"210 words · ~1:24 · 11 Nov 14:05" (the words and the length of the narration lines, at the language's speaking rate).</summary>
    string Meta(Concept concept);

    /// <summary>"New", "Approved", "Queued" or "Produced" (empty for another status or none).</summary>
    string Status(ConceptStatus? status);

    /// <summary>Where a queued or produced concept is changed (empty for an editable one).</summary>
    string ReadOnlyNote(ConceptStatus? status);
}
