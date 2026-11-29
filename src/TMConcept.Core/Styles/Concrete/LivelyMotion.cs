namespace TMConcept.Core.Styles;

/// <summary>Lively motion: something changes every 2–3 s, walkers on the routes; contradicts the relaxed tempo's targets.</summary>
public sealed class LivelyMotion : MotionProfileBase
{
    /// <inheritdoc />
    public override MotionIntensity Kind => MotionIntensity.Lively;

    /// <inheritdoc />
    public override string Token => "lively";

    /// <inheritdoc />
    public override string PlanText => """
        Motion: lively. Something changes on screen every 2-3 seconds: a beat for every sentence, walkers travelling on the routes,
        counters, highlights and camera moves between the places.

        """;

    /// <inheritdoc />
    public override string CodeWords => "more movement and quicker entrances (about 0.7× the usual length), a little overshoot";

    /// <inheritdoc />
    protected override Speech.NarrationTempo? ContradictedTempo => Speech.NarrationTempo.Relaxed;
}
