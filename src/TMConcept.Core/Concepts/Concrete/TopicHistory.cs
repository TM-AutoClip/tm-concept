using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>
/// A profile's past topics in three groups (release 3, report "concept-konu-istem-yatay" §1, the developer's decision 4 of 29 Nov 2026: "a
/// title whose video was made is never suggested again; a concept without a video may come back with another angle or type"):
/// <list type="bullet">
/// <item><see cref="Produced"/>: its video was made (the concept is marked produced, a video record or a vote points at it), or a sibling
/// concept of the same <see cref="Concept.Topic"/> got one: the topic is done.</item>
/// <item><see cref="Disliked"/>: trashed for its topic, no video: explicitly disliked, kept apart.</item>
/// <item><see cref="Retryable"/>: every other concept (new, approved, queued, trashed without a reason or for its telling): "yeniden
/// denenebilir".</item>
/// </list>
/// <see cref="Blocked"/> is the hard filter of the topic suggestions (folded, <see cref="TurkishFold"/>): the titles and topics of produced
/// and disliked concepts and the titles of the profile's videos and rated videos (they outlive a deleted concept). Until release 3 every
/// concept title and every picked suggestion was blocked, so a concept that never became a video blocked its topic for ever.
/// Only the result: <see cref="ITopicClassifier"/> sorts the concepts (the one place that decides, read through <see cref="ITopicHistorySource"/>).
/// </summary>
public sealed class TopicHistory : ITopicHistory
{
    private readonly Dictionary<Guid, TopicStanding> _standing;

    /// <summary>The groups as <see cref="ITopicClassifier"/> sorted them (each newest first) and the folded texts that block a suggestion.</summary>
    public TopicHistory(IReadOnlyList<Concept> produced, IReadOnlyList<Concept> retryable, IReadOnlyList<Concept> disliked, IReadOnlySet<string> blocked)
    {
        ArgumentNullException.ThrowIfNull(produced);
        ArgumentNullException.ThrowIfNull(retryable);
        ArgumentNullException.ThrowIfNull(disliked);
        ArgumentNullException.ThrowIfNull(blocked);
        Produced = produced;
        Retryable = retryable;
        Disliked = disliked;
        Blocked = blocked;
        _standing = produced.Select(c => (c.Id, TopicStanding.Produced))
            .Concat(retryable.Select(c => (c.Id, TopicStanding.Retryable)))
            .Concat(disliked.Select(c => (c.Id, TopicStanding.Disliked)))
            .ToDictionary(p => p.Id, p => p.Item2);
    }

    /// <summary>A profile without a past.</summary>
    public static TopicHistory Empty { get; } = new([], [], [], new HashSet<string>(StringComparer.Ordinal));

    /// <summary>Concepts whose video (or whose topic's video) was made, newest first.</summary>
    public IReadOnlyList<Concept> Produced { get; }

    /// <summary>Concepts without a video that may be tried again, newest first.</summary>
    public IReadOnlyList<Concept> Retryable { get; }

    /// <summary>Concepts trashed for their topic without a video, newest first.</summary>
    public IReadOnlyList<Concept> Disliked { get; }

    /// <summary>Folded titles and topics a new suggestion must not equal.</summary>
    public IReadOnlySet<string> Blocked { get; }

    /// <summary>The standing of a concept of the profile; an unknown id (a new concept) is retryable (nothing blocks it).</summary>
    public TopicStanding Of(Guid conceptId) => _standing.GetValueOrDefault(conceptId, TopicStanding.Retryable);

    /// <summary>Whether a new concept close to <paramref name="conceptId"/> is only marked similar, never thrown away (a retryable concept).</summary>
    public bool Soft(Guid conceptId) => _standing.TryGetValue(conceptId, out var standing) && standing == TopicStanding.Retryable;
}
