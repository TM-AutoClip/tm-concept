using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;

namespace TMConcept.Core.Videos;

/// <summary>
/// D · scene images with the profile's images step (off = no image call at all). A failure stops the video before the code call; fewer
/// pictures than scenes too. F10 (0.1.49): a video whose plan is shown first gets only its image prompts now and grey placeholders under the
/// images' names; the images are paid for after the plan is approved (<see cref="PlanReviewVideoStep"/>, which also finishes this row).
/// </summary>
public sealed class ImagesVideoStep(ISceneImageMaker maker, ILogger<ImagesVideoStep> logger) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 300;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return choices.ImagesOn ? [(VideoStepKind.Images, 15)] : [];
    }

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!run.Choices.ImagesOn)
        {
            return;
        }

        if (run.Reviewing)
        {
            run.ImageSet = await maker.GuardAsync(() => maker.PlanAsync(run, cancellationToken)).ConfigureAwait(false);
            run.ImagePrompts = run.ImageSet.Prompts;
            run.SceneImages = await maker.PlaceholdersAsync(run, run.ImagePrompts.Count, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            (run.SceneImages, run.ImagePrompts, run.ImageSet) = await maker.MakeAsync(run, cancellationToken).ConfigureAwait(false);
        }

        var scenes = run.Written.Count;
        if (run.SceneImages.Count < scenes)
        {
            // Chosen images and fewer pictures than scenes: a scene would show nothing (stopped before the paid code call).
            logger.LogError(LogEvents.OnScreen, "{Images} scene images for {Scenes} scenes; the video is stopped", run.SceneImages.Count, scenes);
            throw new VideoException(string.Create(CultureInfo.InvariantCulture, $"{run.SceneImages.Count} scene images were made for {scenes} scenes."))
            {
                Code = "images",
            };
        }

        if (!run.Reviewing)
        {
            await maker.PicturesAsync(run, cancellationToken).ConfigureAwait(false);
            run.Steps.Finish(VideoStepKind.Images);
        }
    }
}
