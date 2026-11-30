namespace TMConcept.Core.Interest;

/// <summary>A video was made of the concept: the production was spent on this topic.</summary>
public sealed class VideoProducedSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Topic;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.VideoProduced;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.ProducedAt;
}
