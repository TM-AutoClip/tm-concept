namespace TMConcept.Core.Videos;

/// <summary>
/// Release 4: a long video drawn by the app is planned in parts (<see cref="Plans.PlanParts"/>, the length's
/// <see cref="Lengths.IVideoLength.PlanScenesPerCall"/>); this line counts the whole plan, every part with its own repair
/// (<see cref="IPlanPartsCost"/>), and the code line then counts nothing (review of release 4: the parts were added on top of a whole
/// 64 000-token code call before). Nothing for a short video (one part, the code line counts it as before), the free code or without a code model.
/// </summary>
public sealed class PlanPartsCostLine(IPlanPartsCost plans) : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 150;

    /// <inheritdoc />
    public Costs.CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return plans.Parts(input) < 2 ? Costs.CostEstimate.Zero : plans.Calls(input, repair: true);
    }
}
