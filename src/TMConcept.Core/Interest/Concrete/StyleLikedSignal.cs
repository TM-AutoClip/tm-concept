using TMConcept.Core.Videos;

namespace TMConcept.Core.Interest;

/// <summary>👍 on the video counts once for the concept type it was told as (style, apart from the topic).</summary>
public sealed class StyleLikedSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Style;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.StyleLiked;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.Vote == VideoVote.Like ? item.VotedAt : null;

    /// <inheritdoc />
    protected override bool NeedsType => true;
}
