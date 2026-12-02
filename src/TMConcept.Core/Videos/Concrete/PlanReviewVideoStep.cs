using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// F10 (0.1.49), only when the plan is shown first: the plan is made with the placeholders and shown as still frames; the video waits for the
/// user's answer (the queue waits on it, the page stays free). Notes: all of them go into one new plan call, and the new plan is shown again.
/// Rejected: the video stops before any image is paid for. Approved: with "one scene first" the first scene's image is made and the scene
/// drawn and shown, and the video waits once more; then the other images are made and the images row ends. Night mode switched on before a
/// wait skips it (nobody is there). It reports under the images and the code rows (no row of its own).
/// </summary>
public sealed class PlanReviewVideoStep(IVideoAssembler assembler, ISceneImageMaker maker, ILogger<PlanReviewVideoStep> logger,
    Plans.IPlanDrawer drawer) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 500;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices) => [];

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!run.Reviewing)
        {
            return;
        }

        var input = run.Input ?? throw new InvalidOperationException("The plan review runs after the timing.");
        var context = run.Context ?? throw new InvalidOperationException("The plan review runs after the timing.");
        await ReviewAsync(run, input, context, cancellationToken).ConfigureAwait(false);
        run.Context = context with { Planned = true };
        if (run.ImageSet is not null && run.ImageModel is not null)
        {
            await maker.PicturesAsync(run, cancellationToken).ConfigureAwait(false);
            run.Steps.Finish(VideoStepKind.Images);
        }
    }

    private async Task ReviewAsync(VideoRun run, RenderInput input, PlanContext context, CancellationToken cancellationToken)
    {
        var job = run.Job;
        var engine = run.Engine;
        var review = job.Review!;
        var options = job.Options;
        IReadOnlyList<SceneNote>? notes = null;
        var previous = string.Empty;
        for (var round = 1; ; round++)
        {
            previous = await assembler.DraftPlanAsync(job.CodeModel, options, input, run.Work, run.Id, run.Steps, context, notes, previous, cancellationToken)
                .ConfigureAwait(false);
            if (review.NightMode)
            {
                logger.LogInformation("Night mode: the plan is not shown, the video goes on");
                break;
            }

            var sheet = await assembler.PreviewAsync(engine, options, input, run.Work, "plan-" + round.ToString(CultureInfo.InvariantCulture), int.MaxValue,
                cancellationToken).ConfigureAwait(false);
            logger.LogInformation("The plan (round {Round}) waits for the user's approval", round);
            var answer = await review.PlanAsync(new PlanPreview(sheet, PlanReviewRules.Scenes(input), round), cancellationToken).ConfigureAwait(false);
            if (answer.Decision == PlanReviewDecision.Reject)
            {
                logger.LogWarning(LogEvents.OnScreen, "The plan was rejected; the video is stopped before its images");
                throw new VideoException("The plan was not approved.") { Code = "rejected" };
            }

            notes = answer.Notes.Where(n => n.Text.Trim().Length > 0).ToList();
            if (answer.Decision == PlanReviewDecision.Approve || notes.Count == 0)
            {
                logger.LogInformation("The plan was approved (round {Round})", round);
                break;
            }
        }

        if (run.ImageSet is not { } set || run.ImageModel is null)
        {
            await FirstSceneAsync(run, input, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (PlanReviewRules.FirstScene(drawer.Draws(engine.Dialect, options.Settings), options.Settings, review))
        {
            await maker.GuardAsync(() => maker.DrawAsync(run, set, 1, cancellationToken)).ConfigureAwait(false);
            await FirstSceneAsync(run, input, cancellationToken).ConfigureAwait(false);
        }

        await maker.GuardAsync(() => maker.DrawAsync(run, set, set.Prompts.Count, cancellationToken)).ConfigureAwait(false);
    }

    /// <summary>"One scene first": the first scene drawn (with its real image when there is one) is shown and the video waits once more.</summary>
    private async Task FirstSceneAsync(VideoRun run, RenderInput input, CancellationToken cancellationToken)
    {
        var job = run.Job;
        var review = job.Review!;
        if (!PlanReviewRules.FirstScene(drawer.Draws(run.Engine.Dialect, job.Options.Settings), job.Options.Settings, review))
        {
            return;
        }

        var sheet = await assembler.PreviewAsync(run.Engine, job.Options, input, run.Work, "first-scene", 1, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("The first scene waits for the user's approval");
        if (!await review.FirstSceneAsync(new PlanPreview(sheet, PlanReviewRules.Scenes(input).Take(1).ToList(), 1, FirstScene: true), cancellationToken)
            .ConfigureAwait(false))
        {
            logger.LogWarning(LogEvents.OnScreen, "The first scene was rejected; the video is stopped before the other images");
            throw new VideoException("The first scene was not approved.") { Code = "rejected" };
        }
    }
}
