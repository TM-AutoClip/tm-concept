using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;

namespace TMConcept.Core.Videos;

/// <summary>
/// E + F · the video code from the model (its safety check and one repair after a rejected check), the render (one repair with the error
/// text): <see cref="VideoAssembler.CodeAndRenderAsync"/>, shared with the later versions. A video drawn by the app gets the image points
/// model (0.1.33, optional: off or not ready = the plan's own guesses).
/// </summary>
public sealed class CodeRenderVideoStep(IVideoAssembler assembler, IStepModelResolver resolver, ILogger<CodeRenderVideoStep> logger,
    Plans.IPlanDrawer drawer, Profiles.IChoiceScopes scopes) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 600;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices) => [(VideoStepKind.Code, 15), (VideoStepKind.Render, 40)];

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var job = run.Job;
        var input = run.Input ?? throw new InvalidOperationException("The code is written after the timing.");
        var context = run.Context ?? throw new InvalidOperationException("The code is written after the timing.");
        run.Rendered = await assembler.CodeAndRenderAsync(run.Engine, job.CodeModel, job.Options, input, run.Work, run.Id, run.Steps, cancellationToken,
            context with
            {
                PointsModel = drawer.Draws(run.Engine.Dialect, job.Options.Settings) && run.SceneImages.Count > 0
                    ? await PointsModelAsync(scopes.Of(new JobShapeSource(job.Profile, job.Concept)), cancellationToken).ConfigureAwait(false)
                    : null,
            })
            .ConfigureAwait(false);
    }

    /// <summary>
    /// The image points model of a video drawn by the app (0.1.33, optional): null when it is off or cannot be made ready (the plan's own
    /// guesses are used then; an overlay never stops a video).
    /// </summary>
    private async Task<ResolvedModel?> PointsModelAsync(Profiles.ChoiceScope scope, CancellationToken cancellationToken)
    {
        var choice = await resolver.ChoiceAsync(PipelineSteps.ImagePoints, scope, cancellationToken).ConfigureAwait(false);
        if (StepModelResolver.IsOff(choice))
        {
            return null;
        }

        try
        {
            return await resolver.ResolveAsync(PipelineSteps.ImagePoints, choice, cancellationToken).ConfigureAwait(false);
        }
        catch (ModelNotReadyException ex)
        {
            logger.LogWarning("The image points model is not ready (no {Missing}); the plan's own guesses are used", ex.MissingName);
            return null;
        }
    }
}
