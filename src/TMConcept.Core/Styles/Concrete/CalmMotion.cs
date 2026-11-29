namespace TMConcept.Core.Styles;

/// <summary>Calm motion: slow, few movements; one or two beats per scene, no walkers; contradicts the tight tempo's targets.</summary>
public sealed class CalmMotion : MotionProfileBase
{
    /// <inheritdoc />
    public override MotionIntensity Kind => MotionIntensity.Calm;

    /// <inheritdoc />
    public override string Token => "calm";

    /// <inheritdoc />
    public override string PlanText => """
        Motion: calm. One or two beats per scene, no walkers, few camera moves; a scene's routes and pins may all be shown at once.

        """;

    /// <inheritdoc />
    public override string CodeWords => "few, slow movements with gentle easing (about 1.5× longer animations)";

    /// <inheritdoc />
    protected override Speech.NarrationTempo? ContradictedTempo => Speech.NarrationTempo.Tight;
}
