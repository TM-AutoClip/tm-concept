using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>
/// A · prepare (no model is paid): the quality check's model (F11, 0.1.50: only when the template reviews; a missing one is a yellow
/// warning), the chosen voice and image model made ready (a chosen model that cannot be made ready stops the video: the developer's rule of
/// 16 Nov 2026), an image engine that cannot run here at all (<see cref="IImageEngine.Problem"/>) stops it before the paid prompt call; the
/// concept's scenes (the placeholders of the text are read: pauses and speed for the voice, transitions for the scenes), the work folder,
/// the background music copied and read, the template's spoken closing added to the last scene.
/// </summary>
public sealed class PrepareVideoStep(ISpeechService speech, IStepModelResolver resolver, IEnumerable<IImageEngine> images, IVideoAssembler assembler,
    Styles.IStyleResolver styles, Scenes.ISceneFormat format, Frames.IFrameShapeCatalog frames, ILogger<PrepareVideoStep> logger,
    Plans.IPlanDrawer drawer, IQualityRules qualityRules, IJobShape shape) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 100;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices) => [(VideoStepKind.Prepare, 2)];

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var job = run.Job;
        var profile = job.Profile;
        var options = job.Options;
        run.Reviewer = await ReviewerAsync(options, run.Choices.Reviewer, run.Warnings, cancellationToken).ConfigureAwait(false);
        run.Report = new QualityReport
        {
            Mode = qualityRules.Mode(options.Settings),
            Reviewer = run.Reviewer is null ? string.Empty : run.Reviewer.Model.Provider + "/" + run.Reviewer.Model.Id,
        };

        // The chosen voice and image model are made ready first (inside the run, so its Prepare row shows the failure).
        run.Steps.Report(VideoStepKind.Prepare, 0);
        if (run.Choices.SpeechOn)
        {
            try
            {
                run.Voice = await speech.SetupAsync(run.Choices.Speech!, profile, cancellationToken).ConfigureAwait(false);
            }
            catch (SpeechException ex)
            {
                logger.LogError(LogEvents.OnScreen, "The narration model is not ready ({Code}); the video is stopped", ex.Code);
                throw new VideoException(ex.Message, ex) { Code = "speech" };
            }
        }

        if (run.Choices.ImagesOn)
        {
            ResolvedModel imageModel;
            try
            {
                imageModel = await resolver.ResolveAsync(PipelineSteps.Images, run.Choices.Images, cancellationToken).ConfigureAwait(false);
            }
            catch (ModelNotReadyException ex)
            {
                logger.LogError(LogEvents.OnScreen, "The image model is not ready (no {Missing}); the video is stopped", ex.MissingName);
                throw new VideoException(ex.Message, ex) { Code = "images" };
            }

            run.ImageModel = imageModel;

            // A local engine that cannot start here (no Visual C++ runtime, no driver for the chosen build) stops the video now, before the
            // paid image prompt call (0.1.15's AMD tester paid for it, then sd-cli ended with 0xC0000135).
            if (images.FirstOrDefault(e => e.Code == imageModel.Model.Provider)?.Problem(imageModel) is { } problem)
            {
                logger.LogError(LogEvents.OnScreen, "The image engine cannot run on this computer ({Code}: {Detail}); the video is stopped", problem.Code,
                    problem.Detail);
                throw new VideoException(problem.Detail) { Code = problem.Code };
            }
        }

        if (run.Voice is null && options.Settings?.WithoutVoice() is { } shown && !ReferenceEquals(shown, options.Settings))
        {
            // A spoken closing without a voice would only lengthen a silent scene (and be lost with subtitles off): this video's snapshot
            // shows it on the closing card instead, so the overlay, the code's input and a later version agree.
            logger.LogWarning("The template's closing is spoken but narration is off; it is shown on the closing card instead");
            options.Settings = shown;
        }

        var split = format.Split(job.Concept.Content);
        if (split.Scenes.Count == 0 || split.Scenes.All(s => s.Narration.Length == 0))
        {
            throw new VideoException("The concept has no scenes: " + string.Join(" ", split.Problems)) { Code = "scenes" };
        }

        Directory.CreateDirectory(run.Work);

        // The template's background music (0.1.44): copied and read before anything is paid for; a damaged file stops the video here.
        run.Music = await assembler.PrepareMusicAsync(options.Settings, null, run.Work, cancellationToken).ConfigureAwait(false);

        // The template's spoken closing: its sentence (in the video's language) ends the last scene's narration before the voice reads it, so
        // the timing follows the real clip, the subtitles show it and a later version keeps it. Images are made from the scenes as written.
        var closing = styles.Closing(options.Settings, profile.ContentLanguage);
        run.Written = split.Scenes;
        run.Scenes = closing is { Voice: true } ? Styles.ClosingNarration.Append(split.Scenes, closing.Sentence) : split.Scenes;

        // The size and whether the plan is shown first (F10, 0.1.49) are fixed now: nothing after this changes the profile's format, the
        // engine, the template's plan review or the review answerer.
        (run.Width, run.Height) = frames.Of(shape.FormatOf(new JobShapeSource(profile, job.Concept))).Size();
        run.Reviewing = PlanReviewRules.Waits(drawer.Draws(run.Engine.Dialect, options.Settings), options.Settings, job.Review);
        run.Steps.Finish(VideoStepKind.Prepare);
    }

    /// <summary>
    /// The quality check step's model (F11, 0.1.50) when the template's quality mode reviews: null in Fast mode; null with a yellow warning when
    /// the step is off or its model cannot be made ready (the video is made without the check: a review never stops a video).
    /// </summary>
    private async Task<ResolvedModel?> ReviewerAsync(VideoOptions options, StepModelChoice? choice, List<string> warnings, CancellationToken cancellationToken)
    {
        if (!qualityRules.Reviews(options.Settings))
        {
            return null;
        }

        if (!StepModelResolver.IsOff(choice))
        {
            try
            {
                return await resolver.ResolveAsync(PipelineSteps.QualityCheck, choice, cancellationToken).ConfigureAwait(false);
            }
            catch (ModelNotReadyException ex)
            {
                logger.LogWarning(LogEvents.OnScreen, "The quality check model is not ready (no {Missing}); the video is made without the check", ex.MissingName);
            }
        }
        else
        {
            logger.LogWarning(LogEvents.OnScreen, "The template asks for a quality check but no quality check model is chosen; the video is made without it");
        }

        warnings.Add(VideoWarnings.QualityNoReviewer);
        return null;
    }
}
