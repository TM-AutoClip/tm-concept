using TMConcept.Core.Videos;

namespace TMConcept.Core.Interest;

/// <summary>👎 on the video counts once against its concept type.</summary>
public sealed class StyleDislikedSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Style;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.StyleDisliked;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.Vote == VideoVote.Dislike ? item.VotedAt : null;

    /// <inheritdoc />
    protected override bool NeedsType => true;
}
