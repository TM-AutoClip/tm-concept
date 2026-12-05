using TMConcept.Core.Profiles;
using TMConcept.Core.Text;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Concepts;

/// <summary>
/// <see cref="ITopicHistorySource"/>: the profile's concepts of the job's direction (no content), its video records of that direction, its
/// votes and its picked topic suggestions, sorted by <see cref="ITopicClassifier"/>. Plan 0.1.92: a concept counts in its own direction, a
/// made video in the direction of its picture (<see cref="IShapeMembership"/>; a record without a picture size, which cannot be placed,
/// counts in every direction), a vote in its concept's direction (a vote whose concept is gone counts in every direction); a picked
/// suggestion carries no direction: one a concept of the profile carries as its topic follows that concept, the rest stay shared.
/// </summary>
public sealed class TopicHistorySource(IConceptStore concepts, IVideoStore videos, IVideoRatingStore ratings, ITopicSuggestionStore suggestions,
    ITopicClassifier classifier, IJobShape shapes, IShapeMembership members) : ITopicHistorySource
{
    private static readonly ConceptStatus[] AllStatuses = Enum.GetValues<ConceptStatus>();

    /// <inheritdoc />
    public Task<TopicHistory> ReadAsync(IJobShapeSource job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        return ReadAsync(job.Profile, shapes.FormatOf(job), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TopicHistory> ReadAsync(IProfile profile, VideoFormat format, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var every = await concepts.ListAsync(profile.Id, AllStatuses, false, cancellationToken).ConfigureAwait(false);
        var all = every.Where(c => members.Holds(profile, c, format)).ToList();
        var others = every.Select(c => c.Id).Except(all.Select(c => c.Id)).ToHashSet();
        var made = (await videos.ListAsync(profile.Id, cancellationToken).ConfigureAwait(false)).Where(v => members.Holds(v, format)).ToList();
        var votes = (await ratings.ListAsync(profile.Id, cancellationToken).ConfigureAwait(false))
            .Where(r => r.ConceptId is not { } id || !others.Contains(id)).ToList();

        // A picked suggestion a concept of any direction carries as its topic follows that concept's standing in that concept's direction
        // (plan 0.1.92 review): only the suggestions no concept of the profile carries stay shared, so a topic picked for one direction is
        // never blocked in the other as unbound.
        var bound = every.Where(c => c.Topic.Length > 0).Select(c => TurkishFold.Fold(c.Topic)).ToHashSet(StringComparer.Ordinal);
        var picked = (await suggestions.ListAsync(profile.Id, int.MaxValue, cancellationToken).ConfigureAwait(false))
            .Where(s => s.Outcome == TopicOutcome.Picked && !bound.Contains(TurkishFold.Fold(s.Text))).Select(s => s.Text).ToList();
        return classifier.Classify(new TopicPast(all, made.Where(v => v.ConceptId is not null).Select(v => v.ConceptId!.Value).ToHashSet(),
            [.. made.Select(v => v.Title)], votes, picked));
    }
}
