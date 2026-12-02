using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;
using TMConcept.Core.Text;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="DocumentTopicFinder"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IDocumentTopicFinder
{
    /// <summary>The estimate of one press (no network, no model of this computer).</summary>
    Task<CostEstimate> EstimateAsync(Profile profile, CatalogModel model, string subject, IReadOnlyList<Guid> documents, int count, string language,
        CancellationToken cancellationToken, DocumentPageRange? pages = null);

    /// <summary>Finds <paramref name="count"/> topics; <paramref name="progress"/> gets the call's steps.</summary>
    Task<DocumentTopics> FindAsync(Profile profile, ResolvedModel model, string subject, IReadOnlyList<Guid> documents, int count, string language,
        IProgress<ChatProgress>? progress, CancellationToken cancellationToken, DocumentPageRange? pages = null, IReadOnlyList<DocumentChunk>? digest = null);
}
