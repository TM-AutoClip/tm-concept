using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Plans;

/// <summary>Plans a video's scenes with a model: the draft plan and the placed one (code layout: callers depend on this contract).</summary>
public interface IScenePlanner
{
    /// <summary>Plans every scene of <paramref name="request"/>'s input (sets <see cref="Render.RenderScene.Plan"/>); returns the scenes without a plan of their own.</summary>
    Task<int> PlanAsync(PlanRequest request, IVideoStepProgress steps, CancellationToken cancellationToken);

    /// <summary>
    /// The same as <see cref="PlanAsync"/>, with the answer the plan was read from (F10, 0.1.49: a previewed plan is planned again from it and
    /// the user's notes, <see cref="PlanRequest.Notes"/>).
    /// </summary>
    Task<(int Missing, string Answer)> DraftAsync(PlanRequest request, IVideoStepProgress steps, CancellationToken cancellationToken);

    /// <summary>
    /// F10 (0.1.49): the image points of a plan made before its images (a previewed plan; <see cref="Render.RenderScene.Plan"/> is set), placed
    /// now that the images are there; nothing without an image points model. The plan's timing is not changed (the points are places, not times).
    /// </summary>
    Task PlaceAsync(PlanRequest request, IVideoStepProgress steps, CancellationToken cancellationToken);
}
