using TMConcept.Core.Videos;

namespace TMConcept.Core.Interest;

/// <summary>👍 on the video: the approval (the developer's decision 2 of 29 Nov 2026: no separate approve button), the strongest topic signal.</summary>
public sealed class VideoLikedSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Topic;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.VideoLiked;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.Vote == VideoVote.Like ? item.VotedAt : null;
}
