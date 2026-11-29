namespace TMConcept.Core.Styles;

/// <summary>
/// The common part of the motion intensities (S6, B16): a motion contradicts at most one tempo (<see cref="ContradictedTempo"/>), whose
/// targets are then neither asked for nor checked.
/// </summary>
public abstract class MotionProfileBase : IMotionProfile
{
    /// <inheritdoc />
    public abstract MotionIntensity Kind { get; }

    /// <inheritdoc />
    public abstract string Token { get; }

    /// <inheritdoc />
    public abstract string PlanText { get; }

    /// <inheritdoc />
    public abstract string CodeWords { get; }

    /// <summary>The tempo whose targets this motion contradicts; null = none.</summary>
    protected virtual Speech.NarrationTempo? ContradictedTempo => null;

    /// <inheritdoc />
    public bool AllowsTargetsOf(Speech.ITempoProfile tempo)
    {
        ArgumentNullException.ThrowIfNull(tempo);
        return ContradictedTempo != tempo.Kind;
    }
}
