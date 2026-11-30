using TMConcept.Core.Concepts;

namespace TMConcept.Core.Interest;

/// <summary>Trashed for its telling: once against its concept type (the topic itself was fine).</summary>
public sealed class TellingTrashedSignal : InterestSignalBase
{
    /// <inheritdoc />
    protected override InterestAxis Axis => InterestAxis.Style;

    /// <inheritdoc />
    protected override double Weight(InterestSettings settings) => settings.TellingTrashed;

    /// <inheritdoc />
    protected override DateTimeOffset? When(InterestItem item) => item.Trash == TrashReason.Telling ? item.TrashedAt : null;

    /// <inheritdoc />
    protected override bool NeedsType => true;
}
