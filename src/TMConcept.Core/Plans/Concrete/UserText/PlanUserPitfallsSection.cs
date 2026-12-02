namespace TMConcept.Core.Plans;

/// <summary>The drawing style's known pitfalls (0.1.43, F12); nothing for a style without any.</summary>
public sealed class PlanUserPitfallsSection : PlanUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 50;

    /// <inheritdoc />
    protected override string Write(PlanUserContext context) =>
        context.Look.Pitfalls is { Count: > 0 } pitfalls ? "Known pitfalls of this look (avoid them): " + string.Join(" ", pitfalls) + "\n" : string.Empty;
}
