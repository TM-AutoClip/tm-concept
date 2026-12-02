using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The checks of a concept's edited title, summary and text (big classes 2: a part of <see cref="ConceptDetailViewModel"/>; the editor's Save
/// and the AI edit opened from the editor cleaned the typed text with the same lines twice): the cleaning, what stops a save, and the word
/// check of a new title and summary against the profile's other concepts (a look-alike is a yellow note, not a block).
/// </summary>
public interface IConceptEditChecks
{
    /// <summary>The typed title and summary on one line within their limits, the text with one kind of line end and trimmed.</summary>
    (string Title, string Summary, string Content) Clean(string? headline, string? summary, string? text);

    /// <summary>Why a cleaned edit cannot be saved (no title, nothing to narrate); null when it can.</summary>
    string? Problem(string title, string content);

    /// <summary>
    /// The note of a look-alike of <paramref name="title"/> and <paramref name="summary"/> among <paramref name="profile"/>'s other concepts
    /// (every status, <paramref name="card"/> itself left out), or empty.
    /// </summary>
    Task<string> LookAlikeAsync(Profile profile, ConceptCardViewModel card, string title, string summary);
}
