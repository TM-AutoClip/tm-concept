using TMConcept.Core.Videos;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="TopicPast"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITopicPast
{
    /// <summary>See <see cref="TopicPast.Concepts"/>.</summary>
    IReadOnlyList<Concept> Concepts { get; }

    /// <summary>See <see cref="TopicPast.WithVideo"/>.</summary>
    IReadOnlySet<Guid> WithVideo { get; }

    /// <summary>See <see cref="TopicPast.VideoTitles"/>.</summary>
    IReadOnlyList<string> VideoTitles { get; }

    /// <summary>See <see cref="TopicPast.Ratings"/>.</summary>
    IReadOnlyList<VideoRating> Ratings { get; }

    /// <summary>See <see cref="TopicPast.PickedSuggestions"/>.</summary>
    IReadOnlyList<string> PickedSuggestions { get; }
}
