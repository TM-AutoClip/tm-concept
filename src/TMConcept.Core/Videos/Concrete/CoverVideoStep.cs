using Microsoft.Extensions.Logging;
using TMConcept.Core.Covers;

namespace TMConcept.Core.Videos;

/// <summary>
/// The cover (plan 0.1.93), after the video is saved (<see cref="SaveVideoStep"/>, 800): only when a cover text and a cover image model are
/// chosen for the video's direction (<see cref="VideoStepChoices.CoverOn"/>). The video comes first and the cover after it, so the graphics
/// card does one job at a time; <see cref="ICoverMaker"/> makes it from the concept's title and topic and the narration at the video's own
/// shape (<see cref="Frames.IFrameShape.CoverSize"/>). One cover per video, kept as <c>vN/cover.jpg</c> with <c>cover.json</c>.
/// A cover failure NEVER fails the video (the video is already in the library; a throw here would make the run's guard remove it): it is
/// logged as an error, the video is marked coverless (<see cref="CoverState.Failed"/>) and the run ends as a success, so the night mode's
/// error count does not see it. A cancel during the cover ends the same way (coverless); the queue stops on its own token. What the cover
/// paid (also when it failed) is added to the video's cost lines and total; the making and the record's write are
/// <see cref="ICoverProduction"/>'s, shared with "Kapağı yeniden üret" (plan 0.1.94).
/// </summary>
public sealed class CoverVideoStep(ICoverProduction covers, ILogger<CoverVideoStep> logger) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 850;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return choices.CoverOn ? [(VideoStepKind.Cover, 4)] : [];
    }

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!run.Choices.CoverOn)
        {
            return;
        }

        var record = run.Record ?? throw new InvalidOperationException("The cover is made after the video is saved.");
        var concept = run.Job.Concept;

        // Plan 0.1.94: made and recorded the way "Kapağı yeniden üret" does it (ICoverProduction); a new video without a cover is Failed.
        var order = new CoverOrder(record, run.Choices.CoverText, run.Choices.CoverImage, concept.Title, concept.Topic,
            string.Join(' ', run.Scenes.Select(s => s.Narration)), run.Job.Profile.ContentLanguage, run.Steps, string.Empty, CoverState.Failed);
        try
        {
            await covers.MakeAsync(order, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("The cover of video {Id} was canceled; the video is kept without a cover", run.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Every failure of the cover (the model, the key, the picture, the disk, its record line) leaves a coverless video, never a failed one.
            logger.LogError(ex, "The cover of video {Id} could not be made; the video is kept without a cover", run.Id);
        }
    }
}
