using TMConcept.Core.Concepts;

namespace TMConcept.Core.Interest;

/// <summary>Trashed for its topic: a negative topic signal.</summary>
public sealed class TopicTrashedSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Topic;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.TopicTrashed;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.Trash == TrashReason.Topic ? item.TrashedAt : null;
}
