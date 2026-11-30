namespace TMConcept.Core.Videos;

/// <summary>
/// The video code call with its one repair at the high end (<see cref="IVideoCodeCost.Code"/>); nothing without a code model, and nothing for
/// a drawn video planned in parts (review of release 4: <see cref="PlanPartsCostLine"/> counts that whole plan).
/// </summary>
public sealed class CodeCallCostLine(IVideoCodeCost code, IPlanPartsCost plans) : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 100;

    /// <inheritdoc />
    public Costs.CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.Code is null || plans.Parts(input) > 1
            ? Costs.CostEstimate.Zero
            : code.Code(input.Input, input.Profile.ContentLanguage, input.Engine, input.Code, input.Subtitles, input.Style);
    }
}
