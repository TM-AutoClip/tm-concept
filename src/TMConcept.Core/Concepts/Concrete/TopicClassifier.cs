using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>
/// <see cref="ITopicClassifier"/> (release 3, the developer's decision 4 of 29 Nov 2026): a concept is produced when it is marked produced, a video
/// record or a vote points at it, or a sibling of the same <see cref="Concept.Topic"/> got a video; disliked when trashed for its topic without a
/// video; retryable otherwise. Blocked: the titles and topics of produced and disliked concepts, the video titles, the rated titles, and the picked
/// suggestions no concept carries as its topic while the profile has a made concept without a topic (see <see cref="Classify"/>).
/// </summary>
public sealed class TopicClassifier : ITopicClassifier
{
    /// <inheritdoc />
    public TopicHistory Classify(TopicPast past)
    {
        ArgumentNullException.ThrowIfNull(past);
        var concepts = past.Concepts;
        var rated = past.Ratings.Where(r => r.ConceptId is not null).Select(r => r.ConceptId!.Value).ToHashSet();
        bool Made(Concept c) => c.Status == ConceptStatus.Produced || past.WithVideo.Contains(c.Id) || rated.Contains(c.Id);

        // A topic is done once one of its concepts got a video: its siblings without one are not tried again either.
        var doneTopics = concepts.Where(c => c.Topic.Length > 0 && Made(c)).Select(c => TurkishFold.Fold(c.Topic)).ToHashSet(StringComparer.Ordinal);
        var newestFirst = concepts.OrderByDescending(c => c.Number).ToList();
        var produced = newestFirst.Where(c => Made(c) || (c.Topic.Length > 0 && doneTopics.Contains(TurkishFold.Fold(c.Topic)))).ToList();
        var producedIds = produced.Select(c => c.Id).ToHashSet();
        var disliked = newestFirst.Where(c => !producedIds.Contains(c.Id) && c.Status == ConceptStatus.Trashed && c.TrashReason == TrashReason.Topic).ToList();
        var dislikedIds = disliked.Select(c => c.Id).ToHashSet();
        var retryable = newestFirst.Where(c => !producedIds.Contains(c.Id) && !dislikedIds.Contains(c.Id)).ToList();
        var blocked = produced.Concat(disliked).SelectMany(c => new[] { c.Title, c.Topic })
            .Concat(past.VideoTitles)
            .Concat(past.Ratings.Select(r => r.Title))
            .Concat(Unbound(past, produced))
            .Select(TurkishFold.Fold)
            .Where(t => t.Length > 0)
            .ToHashSet(StringComparer.Ordinal);
        return new TopicHistory(produced, retryable, disliked, blocked);
    }

    /// <summary>
    /// The picked suggestions that stay blocked by their own text: those no concept carries as its <see cref="Concept.Topic"/>, while a made concept
    /// without a topic exists. Before release 3 a concept did not store its topic (<c>Version0173</c> left it empty, and a schema step cannot
    /// know it) and the model often renamed the topic in the title; such a picked suggestion may have become one of those made videos, so its
    /// text is kept blocked as before rather than suggested again word for word. A suggestion picked since release 3 has its concept's topic
    /// and follows that concept's standing.
    /// </summary>
    private static IEnumerable<string> Unbound(TopicPast past, List<Concept> produced)
    {
        if (!produced.Any(c => c.Topic.Length == 0))
        {
            return [];
        }

        var bound = past.Concepts.Where(c => c.Topic.Length > 0).Select(c => TurkishFold.Fold(c.Topic)).ToHashSet(StringComparer.Ordinal);
        return past.PickedSuggestions.Where(s => !bound.Contains(TurkishFold.Fold(s)));
    }
}
