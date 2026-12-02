using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Paths;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="DocumentLibrary"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IDocumentLibrary
{
    /// <summary>The folder of the copies.</summary>
    string Folder { get; }

    /// <summary>The file extensions that can be added (".docx", ".md", ".pdf", ".txt").</summary>
    IReadOnlyList<string> Extensions { get; }

    /// <summary>The meaning model.</summary>
    IDocumentEmbedder Embedder { get; }

    /// <summary>Whether an add, a vector run or a delete is going on (the storage manager then removes nothing).</summary>
    bool Busy { get; }

    /// <summary>The documents of a profile, the newest first.</summary>
    Task<IReadOnlyList<SourceDocument>> ListAsync(Guid profileId, CancellationToken cancellationToken);

    /// <summary>The full path of a document's copy (never outside <see cref="Folder"/>).</summary>
    string FileOf(SourceDocument document);

    /// <summary>Adds a file to the profile's documents (every page, no text extraction).</summary>
    Task<DocumentAddResult> AddFileAsync(Guid profileId, string file, IProgress<DocumentProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a file to the profile's documents as <paramref name="read"/> says (0.1.24): only a page range of a PDF, and the text of its scanned
    /// pages read by a text-extraction model. A page range is a document of its own: its title names the pages and it may be added next to
    /// the whole file or another range of it (the same range twice is refused like the same file twice).
    /// </summary>
    Task<DocumentAddResult> AddFileAsync(Guid profileId, string file, DocumentReadOptions read, IProgress<DocumentProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// A quick look at a file before it is added (0.1.24): its pages and how many of a few sampled pages have no text. The same refusals as an
    /// add (<see cref="DocumentRejectedException"/>: <c>type</c>, <c>size</c>, <c>unreadable</c>).
    /// </summary>
    Task<DocumentProbe> ProbeAsync(string file, CancellationToken cancellationToken);

    /// <summary>Adds a web page (<see cref="DocumentKind.Web"/>) or a Wikipedia article (<see cref="DocumentKind.Wikipedia"/>, by address or title in <paramref name="language"/>).</summary>
    Task<DocumentAddResult> AddWebAsync(Guid profileId, DocumentKind kind, string address, string language, IProgress<DocumentProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Adds what was already fetched (a research page, 0.1.22; a web page or article of <see cref="AddWebAsync"/>). With
    /// <paramref name="reuse"/> the profile's document of the same content is given back instead of being refused
    /// (<see cref="DocumentAddResult.Existed"/>), so research finds again what it saved before.
    /// </summary>
    Task<DocumentAddResult> AddFetchedAsync(Guid profileId, FetchedDocument fetched, bool reuse, IProgress<DocumentProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a document: its copy is deleted for good through <paramref name="discard"/> first, and only when that worked are its record,
    /// passages and vectors deleted. A copy that is already gone is nothing to do.
    /// </summary>
    Task DeleteAsync(SourceDocument document, IFolderDiscard discard, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the copies of a deleted profile's documents (its folder) for good through <paramref name="discard"/>: the database
    /// deletes their records and passages with the profile, and the plain-text copies of a deleted channel should not stay readable on disk.
    /// Nothing to do when the profile had none. Waits for a running add or vector run.
    /// </summary>
    Task DiscardProfileAsync(Guid profileId, IFolderDiscard discard, CancellationToken cancellationToken);

    /// <summary>
    /// Makes the meaning search's vectors of every passage that has none yet (after the meaning model was installed). Nothing without the
    /// model. Returns how many were made; a failure goes up (the vectors made before it stay).
    /// </summary>
    Task<int> EmbedMissingAsync(IProgress<DocumentProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// Which pages of each PDF document of the profile (added since 0.1.25) are ready (kept: a text layer or an engine's reading) and which are
    /// still to read; <see cref="DocumentPageState.Unknown"/> for the others. Reads no text, only which pages are kept.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, DocumentPageState>> PageStatesAsync(Guid profileId, IReadOnlyList<SourceDocument> documents,
        CancellationToken cancellationToken);

    /// <summary>
    /// Reads the pages of a PDF document that are still to read (0.1.25: scanned pages never read, or left out by a cancel or a stop) with
    /// <paramref name="read"/>'s engine; the pages read before are taken as kept, so only the missing ones are read (and paid for). The
    /// document's passages are then cut again from all its pages and replace the old ones (their vectors made again when the meaning model is
    /// installed). <see cref="DocumentRejectedException"/> (<c>unreadable</c>) when its copy is gone or it is not such a document.
    /// </summary>
    Task<DocumentAddResult> ReadMissingAsync(SourceDocument document, DocumentReadOptions read, IProgress<DocumentProgress>? progress,
        CancellationToken cancellationToken);
}
