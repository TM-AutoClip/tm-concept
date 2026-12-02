using Microsoft.Extensions.Logging;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="DocumentGrounder"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IDocumentGrounder
{
    /// <summary>The ready documents of <paramref name="profileId"/> among <paramref name="chosen"/> (empty = all ready ones), in the list's order.</summary>
    Task<IReadOnlyList<SourceDocument>> ReadyAsync(Guid profileId, IReadOnlyCollection<Guid> chosen, CancellationToken cancellationToken);

    /// <summary>
    /// The passage tokens a call of <paramref name="profile"/> would carry within <paramref name="budget"/>: the budget, or the whole of the
    /// chosen ready documents when they are shorter (counted from their stored length, nothing is decrypted). Throws like
    /// <see cref="GroundAsync"/> when no chosen document is ready.
    /// </summary>
    Task<long> EstimateTokensAsync(Profile profile, IReadOnlyCollection<Guid> chosen, int budget, CancellationToken cancellationToken,
        DocumentPageRange? pages = null, IReadOnlyList<DocumentChunk>? digest = null);

    /// <summary>
    /// The grounding of one call of <paramref name="profile"/> for <paramref name="query"/> within <paramref name="budget"/> tokens;
    /// <paramref name="used"/>: passages earlier batches of the run sent (they come last), <paramref name="phase"/>: where the spread starts.
    /// <see cref="Providers.ProviderException"/> with the code <c>documents</c> when no chosen document is ready.
    /// </summary>
    Task<DocumentGrounding> GroundAsync(Profile profile, IReadOnlyCollection<Guid> chosen, string query, int budget, bool estimate,
        Func<string, long> tokens, CancellationToken cancellationToken, IReadOnlySet<Guid>? used = null, double phase = 0, DocumentPageRange? pages = null,
        IReadOnlyList<DocumentChunk>? digest = null);
}
