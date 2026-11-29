namespace TMConcept.Core.Plans;

/// <summary>
/// The plan prompt's motion (the profile's look; calm = still, a scene's overlays shown at once; normal = drawn on with the sentences;
/// lively = something changes every 2–3 s, travellers on the routes): the motion's own paragraph (<see cref="Styles.IMotionProfile.PlanText"/>).
/// </summary>
public sealed class PlanMotionSection : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 20;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context) => context.Motion.PlanText;
}
