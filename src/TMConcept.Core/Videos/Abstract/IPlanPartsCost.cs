using TMConcept.Core.Costs;

namespace TMConcept.Core.Videos;

/// <summary>
/// The estimate of a drawn video's scene plan calls in one place (review of release 4): how many parts the plan of a cost input has and what
/// all of them cost. The code line, the plan parts line and the plan notes line read it, so a long video's plan is counted once, the way
/// <see cref="Plans.ScenePlanner"/> makes it (one call per part at <see cref="Plans.PlanLimits.OutputTokens"/>, each with its own repair).
/// </summary>
public interface IPlanPartsCost
{
    /// <summary>
    /// The parts of <paramref name="input"/>'s scene plan: the profile's target length gives the length
    /// (<see cref="Lengths.IVideoLength.PlanScenesPerCall"/>), as the planner reads it; 0 when the app does not draw the video or no code model is
    /// chosen, 1 for a short video.
    /// </summary>
    int Parts(VideoCostInput input);

    /// <summary>
    /// Every part's plan call of <paramref name="input"/>: the plan's system text (read from the cache after the first part), the part's own
    /// scenes as user text, from <see cref="PlanPartsCost.OutputMin"/> to <see cref="Plans.PlanLimits.OutputTokens"/> output tokens; with
    /// <paramref name="repair"/>, one repair per part at the high end. Nothing when there is no part.
    /// </summary>
    CostEstimate Calls(VideoCostInput input, bool repair);
}
