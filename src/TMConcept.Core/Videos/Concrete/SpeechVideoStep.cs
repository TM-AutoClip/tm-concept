using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>
/// B · narration per scene with the profile's narration step (<see cref="SceneNarrator"/>, the same as a new version; cached). Off = a silent
/// video with a warning; a chosen voice that fails stops the video (16 Nov 2026; 0.1.15 went on silent). The voice's worker ends after the
/// last scene, so the card and the main memory are free for the images.
/// </summary>
public sealed class SpeechVideoStep(ISpeechService speech, ISceneNarrator narrator, Styles.IStyleResolver styles, ILogger<SpeechVideoStep> logger) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 200;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return choices.SpeechOn ? [(VideoStepKind.Speech, 20)] : [];
    }

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var profile = run.Job.Profile;
        var steps = run.Steps;
        if (run.Voice is not { } voice)
        {
            // No voice by choice: the video is silent, with a warning.
            run.Warnings.Add(VideoWarnings.SpeechOff);
            logger.LogWarning("Narration is off; the video will be silent");
            return;
        }

        try
        {
            var scenes = run.Scenes;
            var count = scenes.Count;
            var pacing = styles.Pacing(run.Job.Options.Settings);
            steps.Report(VideoStepKind.Speech, 0, done: 0, total: count);
            for (var i = 0; i < count; i++)
            {
                // The scene's script: its pauses and speed placeholders are applied exactly as in a new version.
                var clip = await SceneVoiceAsync(voice, profile.ContentLanguage, i + 1, scenes[i].Script, run, pacing, cancellationToken).ConfigureAwait(false);
                run.Clips.Add(clip);
                steps.Report(VideoStepKind.Speech, (i + 1.0) / count, done: i + 1, total: count);
            }

            run.Warnings.Add(VideoWarnings.AiVoice);
            var skipped = run.Clips.OfType<SpeechClip>().SelectMany(c => c.SkippedWords).Distinct(StringComparer.Ordinal).Count();
            if (skipped > 0)
            {
                // Only the count is logged: the words come from the concept.
                run.Warnings.Add(VideoWarnings.SpeechSkipped);
                logger.LogWarning("The voice left out {Count} words it does not know; the subtitles still show them", skipped);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not Providers.ProviderException and not VideoException)
        {
            // A chosen voice that fails stops the video (16 Nov 2026; 0.1.15 went on silent). An online voice's provider error goes
            // through as it is: the run's guard names it with the provider's own text.
            logger.LogError(LogEvents.OnScreen, ex, "Narration failed; the video is stopped");
            throw new VideoException(ex.Message, ex) { Code = ex is MemoryShortfallException ? "memory" : "speech" };
        }
        finally
        {
            // The voice is not needed until the next video: its worker ends, so the card (a Python voice on CUDA) and the main memory are
            // free for the images.
            await speech.ReleaseAsync(voice, CancellationToken.None).ConfigureAwait(false);
        }

        steps.Finish(VideoStepKind.Speech);
    }

    /// <summary>
    /// One scene's clip (<see cref="SceneNarrator"/>); what an online voice charged for it is spent at once, also when the clip fails or is
    /// canceled halfway (the parts made before were paid for).
    /// </summary>
    private async Task<SpeechClip?> SceneVoiceAsync(SpeechSetup voice, string language, int number, string script, VideoRun run, NarrationPacing pacing,
        CancellationToken cancellationToken)
    {
        decimal cost = 0;
        try
        {
            return await narrator.VoiceAsync(voice, language, number, script, run.Work, pacing, usd => cost += usd, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (cost > 0)
            {
                run.Steps.Spend(new VideoCost { VideoId = run.Id, Step = PipelineSteps.Speech, Usd = cost, Exact = false });
            }
        }
    }
}
