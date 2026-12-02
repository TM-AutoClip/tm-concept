using TMConcept.Core.Documents;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The meaning search of the document library (0.1.21; big classes 2: a part of <see cref="DocumentLibraryViewModel"/>): the meaning model
/// installed only after the confirmation with the download list, then the vectors of every passage that has none yet.
/// </summary>
public interface IDocumentIndexing
{
    /// <summary>Installs the meaning model after its question; the reason when it is not ready (empty: declined without a reason).</summary>
    Task<(bool Ready, string Reason)> InstallAsync();

    /// <summary>
    /// Makes the meaning-search vectors of the passages that have none (the model must be installed): the line to show and whether it is an
    /// error (a stop is not; a failure is logged).
    /// </summary>
    Task<(string Line, bool Error)> IndexAsync(IProgress<DocumentProgress> progress, CancellationToken cancellationToken);
}
