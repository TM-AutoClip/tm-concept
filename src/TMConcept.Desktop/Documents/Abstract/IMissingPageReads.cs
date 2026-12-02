using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The read of missing pages before concepts are written or topics found (0.1.27; big classes 2: a part of <see cref="DocumentLibraryViewModel"/>):
/// which documents it takes, what it remembers of the reads in this app run (pages that cannot be read are not tried again at every press),
/// and the question before an online engine reads (it costs money and sends the pages away).
/// </summary>
public interface IMissingPageReads
{
    /// <summary>
    /// The PDFs of <paramref name="documents"/> a run uses (the ticked ones, or every one when none is ticked) that have pages to read, less
    /// those read in this app run that miss no more pages than then.
    /// </summary>
    IReadOnlyList<DocumentRowViewModel> Due(IReadOnlyList<DocumentRowViewModel> documents);

    /// <summary>Remembers how many pages of <paramref name="ids"/>' documents in <paramref name="documents"/> are still missing after a read.</summary>
    void Tried(IEnumerable<Guid> ids, IReadOnlyList<DocumentRowViewModel> documents);

    /// <summary>
    /// Whether the engine's install was declined by a read before a run in this app run: then <paramref name="rows"/>' pages are not read
    /// before every run (logged; the row's "Read missing pages" still reads them).
    /// </summary>
    bool Declined(IReadOnlyList<DocumentRowViewModel> rows);

    /// <summary>Remembers a read's engine: a decline of a read before a run (<paramref name="automatic"/>) is kept, a ready engine forgets it.</summary>
    void EngineReady(bool ready, bool automatic);

    /// <summary>Whether <paramref name="model"/> may read <paramref name="rows"/>' missing pages: a local engine may; an online one asks with its estimate.</summary>
    Task<bool> AllowAsync(CatalogModel model, IReadOnlyList<DocumentRowViewModel> rows, long cardBytes);
}
