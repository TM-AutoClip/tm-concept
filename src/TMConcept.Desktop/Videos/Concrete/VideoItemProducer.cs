using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoItemProducer" />
public sealed class VideoItemProducer(IQueueStore queue, IConceptStore concepts, IProfileStore profiles, IVideoSettingsProvider settings,
    IStepModelResolver resolver, IVideoPipeline pipeline, Func<ProductionProgressViewModel> progress, IVideoQueueRunner runner,
    IMusicSourceCatalog musicSources, IVideoOutcomeReport report, IVideoFailureText failures, IAppText text, Memory.IMemoryRelease memory,
    ILogger<VideoItemProducer> logger, IChoiceScopes scopes)
    : VideoItemProducerBase(queue, report, failures, text, memory, logger)
{
    /// <inheritdoc />
    protected override async Task MakeAsync(QueueRowViewModel row, IVideoItemRun run, StrongBox<QueueItemOutcome> outcome, CancellationToken cancellationToken)
    {
        // The item may have been removed (✕) after the run started: then it is not made and costs nothing.
        var stored = (await Queue.ListAsync(row.Item.ProfileId, CancellationToken.None).ConfigureAwait(true)).FirstOrDefault(i => i.Id == row.Item.Id);
        var concept = stored is null ? null : await concepts.GetAsync(row.Item.ConceptId, CancellationToken.None).ConfigureAwait(true);
        if (stored is null || concept is not { Status: ConceptStatus.Queued })
        {
            Logger.LogInformation("Queue item skipped: it was removed or its concept is no longer queued");
            outcome.Value = QueueItemOutcome.Skipped;
            return;
        }

        if (await profiles.GetAsync(row.Item.ProfileId, CancellationToken.None).ConfigureAwait(true) is not { } profile)
        {
            FailedBeforeStart(row, Text["video.error.concept"]);
            return;
        }

        // Everything is the choice of now: the video's settings (the profile's template as it is stored now, so an edit in Settings reaches
        // this video, and its look, music and reference; a change in the middle of the queue reaches this video, never one being made) and
        // the profile's models (saved when the run was prepared): code model and engine, images, narration. Plan 0.1.92: all of them in the
        // video's own direction (its concept's), so a mixed night queue makes each video with its direction's template, look, music and models.
        var scope = scopes.Of(new JobShapeSource(profile, concept));
        var read = await settings.ForRunAsync(scope, CancellationToken.None).ConfigureAwait(true);
        if (read.Settings is not { } chosen)
        {
            Logger.LogWarning("Video not started: the profile's template is {Problem}", read.Problem == VideoSettingsProblem.TemplateGone ? "deleted" : "not chosen");
            FailedBeforeStart(row, Text[read.Problem == VideoSettingsProblem.TemplateGone ? "video.style.gone" : "video.style.none"]);
            return;
        }

        var options = new VideoOptions { Settings = chosen, Subtitles = chosen.Subtitles };
        if (run.Checklist.Rules.WithoutMusic(chosen, run.Checklist.Gaps, run.Checklist.Skipped, musicSources))
        {
            Logger.LogInformation("The template's music file was skipped on purpose; this video is made without music");
        }

        Logger.LogInformation("Queued video starts with template {Id} (subtitles {Subtitles}, progress bar {ProgressBar}, closing {Closing}) "
            + "and the profile's look (style {Style}, motion {Motion}, finishing {Finish})",
            chosen.TemplateId, chosen.Subtitles ? "on" : "off", chosen.ProgressBar ? "on" : "off", chosen.Closing, chosen.DrawStyle,
            chosen.Motion, chosen.Finish ? "on" : "off");
        ResolvedModel model;
        var choice = await resolver.ChoiceAsync(PipelineSteps.VideoCode, scope, CancellationToken.None).ConfigureAwait(true);
        try
        {
            model = await resolver.ResolveAsync(PipelineSteps.VideoCode, choice, CancellationToken.None).ConfigureAwait(true);
        }
        catch (ModelNotReadyException ex)
        {
            Logger.LogWarning("Video not started: the {Step} step has no {Missing}", ex.Step, ex.MissingName);
            FailedBeforeStart(row, ex.Missing == MissingReason.Key ? Text.Format("concepts.no_key", choice?.Provider ?? string.Empty) : Text["video.no_model"]);
            return;
        }

        options.Engine = StepModelResolver.Options(choice).Engine;
        options.CodeProvider = model.Model.Provider;
        options.CodeModel = model.Model.Id;
        options.Images = StepModelResolver.IsOff(await resolver.ChoiceAsync(PipelineSteps.Images, scope, CancellationToken.None).ConfigureAwait(true))
            ? ImageSources.None
            : ImageSources.Model;
        options.Speech = !StepModelResolver.IsOff(await resolver.ChoiceAsync(PipelineSteps.Speech, scope, CancellationToken.None).ConfigureAwait(true));

        var stages = progress();
        row.Progress = stages;
        stages.Begin("work.video", model.Model.Name);
        var made = false;
        try
        {
            // Night mode is read when a memory shortfall happens (ticked meanwhile: nobody is asked, the video fails).
            VideoRecord record;
            using (runner.Unattended(run.NightMode))
            {
                run.Review.VideoTitle = concept.Title;
                record = await pipeline.RunAsync(new VideoJob(concept, profile, options, model) { Review = run.Review }, stages.Reporter, cancellationToken)
                    .ConfigureAwait(true);
            }

            made = true;
            outcome.Value = QueueItemOutcome.Made;
            await Queue.RemoveAsync(row.Item.Id, CancellationToken.None).ConfigureAwait(true);
            run.Last.LastLine = Report.Made(record);
            await run.Last.ShowAttributionAsync(record).ConfigureAwait(true);
        }
        finally
        {
            await stages.FinishAsync(made).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// A video that fails before it starts (its profile is gone, its code model has no key or is not installed): the same red line (logged as
    /// an error) and notification as a failure inside the pipeline, so the stop that follows with night mode off is never silent.
    /// </summary>
    private void FailedBeforeStart(QueueRowViewModel row, string error)
    {
        row.Error = error;
        Report.FailedBeforeStart(row.Title, error);
    }
}
