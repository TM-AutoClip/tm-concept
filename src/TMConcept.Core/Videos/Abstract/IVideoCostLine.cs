using TMConcept.Core.Costs;

namespace TMConcept.Core.Videos;

/// <summary>
/// One part of a video's estimate before anything is paid for (S5 of the code layout report, B19, 29 Nov 2026: before, one method of
/// <see cref="VideoCostEstimator"/> added them up in a chain). The lines come from DI and are added up by <see cref="Order"/> for every
/// concept; a new paid step (the main music, sound effects) is a new line.
/// </summary>
public interface IVideoCostLine
{
    /// <summary>The lines are added in this order (lowest first).</summary>
    int Order { get; }

    /// <summary>What this part of one video costs (<see cref="CostEstimate.Zero"/> when the video does not do it or it runs here).</summary>
    CostEstimate Estimate(VideoCostInput input);
}
