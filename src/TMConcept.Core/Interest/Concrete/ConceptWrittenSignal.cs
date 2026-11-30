namespace TMConcept.Core.Interest;

/// <summary>
/// A concept was written for the topic: the weakest sign of interest, counted with the item's <see cref="InterestItem.WrittenShare"/> (one
/// per topic, a capped share per run), so the model's own output does not feed the interest.
/// </summary>
public sealed class ConceptWrittenSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Topic;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.ConceptWritten;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.WrittenAt;

    /// <inheritdoc />
    protected override double Share(InterestItem item) => item.WrittenShare;
}
