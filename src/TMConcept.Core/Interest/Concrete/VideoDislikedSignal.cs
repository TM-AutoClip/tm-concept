using TMConcept.Core.Videos;

namespace TMConcept.Core.Interest;

/// <summary>👎 on the video: a negative topic signal that outweighs having made it.</summary>
public sealed class VideoDislikedSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Topic;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.VideoDisliked;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.Vote == VideoVote.Dislike ? item.VotedAt : null;
}
