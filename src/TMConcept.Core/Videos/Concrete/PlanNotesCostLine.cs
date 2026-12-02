namespace TMConcept.Core.Videos;

/// <summary>
/// F10 (0.1.49): notes on a previewed plan cost one more plan call (all the notes together): at the high end only, when the app draws the
/// video and the template shows the plan first. Review of release 4: a long video planned in parts plans again every part that has a note, so
/// the high end is every part's call at <see cref="Plans.PlanLimits.OutputTokens"/> (<see cref="IPlanPartsCost"/>).
/// </summary>
public sealed class PlanNotesCostLine(IVideoCodeCost code, IPlanPartsCost plans, Plans.IPlanDrawer drawer) : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 200;

    /// <inheritdoc />
    public Costs.CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Code is null || input.Engine is null || !drawer.Draws(input.Engine.Dialect, input.Style) || input.Style is not { PlanReview: true })
        {
            return Costs.CostEstimate.Zero;
        }

        var again = plans.Parts(input) > 1
            ? plans.Calls(input, repair: false)
            : code.Call(input.Input, input.Profile.ContentLanguage, input.Engine, input.Code, input.Subtitles, input.Style);
        return new Costs.CostEstimate(0, again.MaxUsd, 0, 0, 0);
    }
}
