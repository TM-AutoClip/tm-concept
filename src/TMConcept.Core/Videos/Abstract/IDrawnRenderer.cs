using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// A video drawn by the app's scene drawer (0.1.33; 0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>):
/// its plan, its render, and the plan's draft and preview before the images (F10).
/// </summary>
public interface IDrawnRenderer
{
    /// <summary>E + F of a video drawn by the app: the scene plan, then the app's drawer written without the code check and rendered.</summary>
    Task<RenderOutcome> DrawAsync(IVideoEngine engine, ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id,
        IVideoStepProgress steps, PlanContext context, CancellationToken cancellationToken);

    /// <summary>The scene plan of a video whose template shows it before the images; returns the answer the plan was read from.</summary>
    Task<string> DraftPlanAsync(ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id,
        IVideoStepProgress steps, PlanContext context, IReadOnlyList<SceneNote>? notes, string previous, CancellationToken cancellationToken);

    /// <summary>The still frames of the planned input as one sheet; empty when the render or the sheet failed.</summary>
    Task<string> PreviewAsync(IVideoEngine engine, VideoOptions options, RenderInput input, string work, string name, int scenes,
        CancellationToken cancellationToken);
}
