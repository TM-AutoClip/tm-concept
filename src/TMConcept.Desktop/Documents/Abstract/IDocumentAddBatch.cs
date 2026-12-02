using TMConcept.Core.Documents;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The adds of one press of the document library, one after the other (big classes 2: a part of <see cref="DocumentLibraryViewModel"/>): each
/// one's failure is told by its name and the others go on; a stop ends the batch with its note.
/// </summary>
public interface IDocumentAddBatch
{
    /// <summary>
    /// Runs <paramref name="adds"/> for <paramref name="profile"/>: how many were added and the panel's line, in this order: how many were
    /// added (with <paramref name="countAdded"/>), the notes (a document with no text, an index that could not be made, a stop), the notes the
    /// adds wrote into <paramref name="runNotes"/> while they ran (pages read and by what) and the failures ("name: why"), which make the line
    /// red. Only an unexpected error is thrown.
    /// </summary>
    Task<(int Added, string Line, bool Failed)> RunAsync(IReadOnlyList<(string Name, DocumentAdd Add)> adds, Guid profile, IProgress<DocumentProgress> progress,
        IReadOnlyCollection<string> runNotes, bool countAdded, CancellationToken cancellationToken);
}
