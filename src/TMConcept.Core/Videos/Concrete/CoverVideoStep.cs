using Microsoft.Extensions.Logging;
using TMConcept.Core.Covers;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;

namespace TMConcept.Core.Videos;

/// <summary>
/// The cover (plan 0.1.93), after the video is saved (<see cref="SaveVideoStep"/>, 800): only when a cover text and a cover image model are
/// chosen for the video's direction (<see cref="VideoStepChoices.CoverOn"/>). The video comes first and the cover after it, so the graphics
/// card does one job at a time; <see cref="ICoverMaker"/> makes it from the concept's title and topic and the narration at the video's own
/// shape (<see cref="Frames.IFrameShape.CoverSize"/>). One cover per video, kept as <c>vN/cover.jpg</c> with <c>cover.json</c>.
/// A cover failure NEVER fails the video (the video is already in the library; a throw here would make the run's guard remove it): it is
/// logged as an error, the video is marked coverless (<see cref="CoverState.Failed"/>) and the run ends as a success, so the night mode's
/// error count does not see it. A cancel during the cover ends the same way (coverless); the queue stops on its own token. What the cover
/// paid (also when it failed) is added to the video's cost lines and total.
/// </summary>
public sealed class CoverVideoStep(ICoverMaker maker, IStepModelResolver resolver, IVideoStore videos, IAppPaths paths, Frames.IFrameShapeCatalog frames,
    ILogger<CoverVideoStep> logger) : IVideoStep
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
        var paidBefore = run.Steps.Spent.Count;
        try
        {
            var text = await resolver.ResolveAsync(PipelineSteps.CoverText, run.Choices.CoverText, cancellationToken).ConfigureAwait(false);
            var image = await resolver.ResolveAsync(PipelineSteps.CoverImage, run.Choices.CoverImage, cancellationToken).ConfigureAwait(false);
            var shape = frames.Of(run.Width, run.Height);
            var concept = run.Job.Concept;
            var brief = new CoverBrief(run.Id, concept.Title, concept.Topic, string.Join(' ', run.Scenes.Select(s => s.Narration)),
                run.Job.Profile.ContentLanguage, shape.ImageLine);
            var folder = Path.Combine(paths.LibraryDirectory, record.Folder);
            var file = await maker.MakeAsync(new CoverJob(brief, text, image, folder, shape, run.Steps), cancellationToken).ConfigureAwait(false);
            record.CoverPath = LibraryPaths.Relative(paths.LibraryDirectory, file);
            record.CoverState = CoverState.Made;
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("The cover of video {Id} was canceled; the video is kept without a cover", run.Id);
            Coverless(record);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Every failure of the cover (the model, the key, the picture, the disk) leaves a coverless video, never a failed one.
            logger.LogError(ex, "The cover of video {Id} could not be made; the video is kept without a cover", run.Id);
            Coverless(record);
        }

        var paid = run.Steps.Spent.Skip(paidBefore).ToList();
        try
        {
            await videos.SetCoverAsync(record.Id, record.CoverPath, record.CoverState, paid, CancellationToken.None).ConfigureAwait(false);
            record.TotalUsd += paid.Sum(c => c.Usd);
            record.CostExact &= paid.All(c => c.Exact);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Not even the record's cover line may fail the saved video: the cover file stays in its folder, the record reads coverless.
            logger.LogError(ex, "The cover of video {Id} could not be recorded", run.Id);
        }
    }

    private static void Coverless(VideoRecord record)
    {
        record.CoverPath = string.Empty;
        record.CoverState = CoverState.Failed;
    }
}
