using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The editor's Save of a concept's checked title, summary and text (big classes 2: a part of <see cref="ConceptDetailViewModel"/>): the
/// write, the card shown with it at once, the word check of a new title or summary (only a note) and the AI edits' instructions kept as the
/// profile's wishes for the next concepts.
/// </summary>
public interface IConceptTextSave
{
    /// <summary>
    /// Saves <paramref name="card"/>'s new texts (a new title or summary also drops the meaning check's vectors made from them); null and the
    /// look-alike note (or empty) when saved; the reason when the write failed (a locked database, a full disk: nothing changed, the editor
    /// keeps the text).
    /// </summary>
    Task<(string? Error, string Notice)> SaveAsync(ConceptCardViewModel card, string title, string summary, string content, Profile? profile,
        IReadOnlyCollection<string> wishes);
}
