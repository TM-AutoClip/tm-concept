using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// Taking documents out of the library (0.1.21, 0.1.22; big classes 2: a part of <see cref="DocumentLibraryViewModel"/>): its copy for good and
/// its passages from the database, through the storage manager, so nothing is removed while work runs.
/// </summary>
public interface IDocumentRemoval
{
    /// <summary>
    /// Deletes <paramref name="row"/>'s document after asking (with its size); null when the user said no, otherwise the line to show and
    /// whether it is an error (busy, a file in use, a database failure: logged).
    /// </summary>
    Task<(string Line, bool Error)?> DeleteAsync(DocumentRowViewModel row, string profileName);

    /// <summary>
    /// Takes away the documents <paramref name="ids"/> of <paramref name="profile"/> without a question (a research run's pages the user chose
    /// not to keep, 0.1.22), for good like a delete; the reason when some could not be taken away (empty = all went).
    /// </summary>
    Task<string> RemoveAsync(IReadOnlyCollection<Guid> ids, Profile profile);
}
