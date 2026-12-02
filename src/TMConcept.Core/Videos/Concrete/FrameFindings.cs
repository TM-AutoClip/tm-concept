using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Media;

namespace TMConcept.Core.Videos;

/// <summary>
/// The frame check of a rendered silent video (<see cref="IFrameCheck"/>; 0.1.88, big classes 3: moved unchanged out of
/// <see cref="VideoAssembler"/>): one frame from the middle of each scene and each scene's image from the project folder, sampled small by
/// ffmpeg; every scene's scores are logged. The check never fails a video it could not see.
/// </summary>
public sealed class FrameFindings(IMediaTools media, IFrameCheck check, ILogger<FrameFindings> logger) : IFrameFindings
{
    /// <inheritdoc />
    public async Task<(IReadOnlyList<string> Findings, int Seen)> FindAsync(EngineRenderRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var scenes = request.Input.Scenes;
        if (scenes.Count == 0 || !File.Exists(request.Output))
        {
            return ([], 0);
        }

        IReadOnlyList<FramePixels?> frames;
        try
        {
            frames = await media.SampleAsync(request.Output, scenes.Select(s => (long)Math.Round((s.StartSeconds + (s.DurationSeconds / 2)) * 1000)).ToList(),
                FrameRegion.Whole, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The rendered video could not be sampled for the frame check; it is skipped");
            return ([], 0);
        }

        var findings = new List<string>();
        var scores = new List<string>();
        for (var i = 0; i < scenes.Count && i < frames.Count; i++)
        {
            if (frames[i] is not { } frame)
            {
                continue;
            }

            FramePixels? image = null;
            // A scene drawn as a map, a diagram or a title (0.1.33) does not show its picture: only its emptiness is checked.
            var shown = scenes[i].Plan is not { } scenePlan || scenePlan.Base == Plans.PlanBases.Image;
            var file = scenes[i].Image.Length > 0 && shown ? Path.Combine(request.Folder, scenes[i].Image) : null;
            if (file is not null && File.Exists(file))
            {
                try
                {
                    image = (await media.SampleAsync(file, [0], FrameRegion.Whole, cancellationToken).ConfigureAwait(false)).FirstOrDefault();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Scene {Number}'s image could not be sampled for the frame check", scenes[i].Number);
                }
            }

            var score = check.Score(scenes[i].Number, frame, image);
            scores.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{score.Scene}: deviation {score.Deviation:0.0}{(score.Resemblance is { } r ? $", resemblance {r:0.00}" : string.Empty)}"));
            if (score.Failed)
            {
                findings.Add(score.Finding);
            }
        }

        logger.LogInformation("Frame check: {Scores}", string.Join(" · ", scores));
        return (findings, scores.Count);
    }
}
