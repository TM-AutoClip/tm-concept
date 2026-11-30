using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Concepts;

/// <summary>
/// <see cref="ITopicHistorySource"/>: every concept of the profile (no content), its video records, its votes and its picked topic suggestions,
/// sorted by <see cref="ITopicClassifier"/>.
/// </summary>
public sealed class TopicHistorySource(IConceptStore concepts, IVideoStore videos, IVideoRatingStore ratings, ITopicSuggestionStore suggestions,
    ITopicClassifier classifier) : ITopicHistorySource
{
    private static readonly ConceptStatus[] AllStatuses = Enum.GetValues<ConceptStatus>();

    /// <inheritdoc />
    public async Task<TopicHistory> ReadAsync(Profile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var all = await concepts.ListAsync(profile.Id, AllStatuses, false, cancellationToken).ConfigureAwait(false);
        var made = await videos.ListAsync(profile.Id, cancellationToken).ConfigureAwait(false);
        var votes = await ratings.ListAsync(profile.Id, cancellationToken).ConfigureAwait(false);
        var picked = (await suggestions.ListAsync(profile.Id, int.MaxValue, cancellationToken).ConfigureAwait(false))
            .Where(s => s.Outcome == TopicOutcome.Picked).Select(s => s.Text).ToList();
        return classifier.Classify(new TopicPast(all, made.Where(v => v.ConceptId is not null).Select(v => v.ConceptId!.Value).ToHashSet(),
            [.. made.Select(v => v.Title)], votes, picked));
    }
}
