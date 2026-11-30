using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Interest;

/// <summary>
/// <see cref="IInterestReader"/>: one <see cref="InterestItem"/> per concept of the profile (written, its first video, its vote, its trash
/// reason) and one per vote whose concept is gone (the vote's title copy: made and voted), summed by <see cref="IInterestProfiler"/>.
/// </summary>
public sealed class InterestReader(IConceptStore concepts, IVideoStore videos, IVideoRatingStore ratings, IInterestProfiler profiler) : IInterestReader
{
    private static readonly ConceptStatus[] AllStatuses = Enum.GetValues<ConceptStatus>();

    /// <inheritdoc />
    public async Task<ChannelInterest> ReadAsync(Profile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var all = await concepts.ListAsync(profile.Id, AllStatuses, false, cancellationToken).ConfigureAwait(false);
        var made = (await videos.ListAsync(profile.Id, cancellationToken).ConfigureAwait(false))
            .Where(v => v.ConceptId is not null).GroupBy(v => v.ConceptId!.Value).ToDictionary(g => g.Key, g => g.Min(v => v.CreatedAtUtc));
        var votes = await ratings.ListAsync(profile.Id, cancellationToken).ConfigureAwait(false);
        var byConcept = votes.Where(r => r.ConceptId is not null).GroupBy(r => r.ConceptId!.Value).ToDictionary(g => g.Key, g => g.First());
        var items = all.Select(c => Item(c, made, byConcept)).ToList();
        var known = all.Select(c => c.Id).ToHashSet();
        // A vote whose concept is gone still counts written + made + vote (1 + 3 + 6 for a like), as the settings say.
        items.AddRange(votes.Where(r => r.ConceptId is not { } id || !known.Contains(id)).Select(r => new InterestItem
        {
            Title = r.Title,
            WrittenAt = r.RatedAtUtc,
            ProducedAt = r.RatedAtUtc,
            Vote = r.Vote,
            VotedAt = r.RatedAtUtc,
        }));
        return profiler.Build(items, OutputLanguages.Of(profile.ContentLanguage), profile.ConceptText);
    }

    private static InterestItem Item(Concept concept, Dictionary<Guid, DateTimeOffset> made, Dictionary<Guid, VideoRating> votes)
    {
        var vote = votes.GetValueOrDefault(concept.Id);
        DateTimeOffset? produced = made.TryGetValue(concept.Id, out var at) ? at
            : concept.Status == ConceptStatus.Produced ? concept.DecidedAtUtc ?? concept.CreatedAtUtc
            : vote?.RatedAtUtc;
        return new InterestItem
        {
            Title = concept.Title,
            Topic = concept.Topic,
            ConceptType = concept.ConceptType,
            WrittenAt = concept.CreatedAtUtc,
            RunId = concept.RunId,
            ProducedAt = produced,
            Vote = vote?.Vote,
            VotedAt = vote?.RatedAtUtc,
            Trash = concept.Status == ConceptStatus.Trashed ? concept.TrashReason : TrashReason.None,
            TrashedAt = concept.Status == ConceptStatus.Trashed ? concept.DecidedAtUtc ?? concept.CreatedAtUtc : null,
        };
    }
}
