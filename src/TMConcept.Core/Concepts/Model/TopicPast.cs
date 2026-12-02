using TMConcept.Core.Videos;

namespace TMConcept.Core.Concepts;

/// <summary>
/// What <see cref="ITopicClassifier"/> sorts (release 3): every concept of a profile (any order; content not needed), the ids of the concepts a
/// video record points at, the titles of its videos, its votes (a vote means a made video) and the texts of its picked topic suggestions.
/// </summary>
public sealed record TopicPast(IReadOnlyList<Concept> Concepts, IReadOnlySet<Guid> WithVideo, IReadOnlyList<string> VideoTitles, IReadOnlyList<VideoRating> Ratings,
    IReadOnlyList<string> PickedSuggestions) : ITopicPast
{
    /// <summary>Only concepts (no video records, votes or suggestions).</summary>
    public static TopicPast Of(IReadOnlyList<Concept> concepts) => new(concepts, new HashSet<Guid>(), [], [], []);
}
