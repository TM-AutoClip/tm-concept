using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Documents;

namespace TMConcept.Core.Research;

/// <summary>The contract of <see cref="ResearchRun"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IResearchRun
{
    /// <summary>Searches every backend of <paramref name="backends"/> for <paramref name="request"/> and picks the pages to fetch.</summary>
    Task<ResearchCandidates> SearchAsync(ResearchRequest request, IReadOnlyList<IResearchBackend> backends, IProgress<ResearchProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Fetches <paramref name="picked"/> one by one and saves each into the profile's documents, within the page count, the byte budget and
    /// the time limit of <paramref name="request"/>. A page that fails or does not fit is skipped with its reason (a page past the page count
    /// too); a page whose text could not be read is counted as added (so it is taken away with the others) but not used. Every document
    /// this run adds goes into <paramref name="added"/> the moment it is saved, so a cancel or an error midway still tells the caller what
    /// to take away.
    /// </summary>
    Task<ResearchSaved> SaveAsync(Guid profileId, IReadOnlyList<ResearchHit> picked, IReadOnlyList<IResearchBackend> backends, ResearchRequest request,
        ICollection<Guid>? added, IProgress<ResearchProgress>? progress, CancellationToken cancellationToken);
}
