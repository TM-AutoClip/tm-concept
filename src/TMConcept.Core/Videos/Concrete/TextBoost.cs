using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The on-screen text boost of a video with readable text (<see cref="RenderStyle.OutlineBoost"/>; 0.1.88, big classes 3: moved unchanged
/// out of <see cref="VideoAssembler"/>): every scene image is measured as a whole against the text colour (where the code puts its text is
/// not known) and the strongest need wins, so the text stays readable on every scene. Scenes without an image keep the normal outline (the
/// code draws on the template's own colours). An image that cannot be read is logged and left out.
/// </summary>
public sealed class TextBoost(IMediaTools media, ITextBackdrop backdrop, IVideoWorkLayout layout, ILogger<TextBoost> logger) : ITextBoost
{
    /// <inheritdoc />
    public async Task BoostAsync(RenderInput input, string work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Style is not { Outline.Length: > 0 } style)
        {
            return;
        }

        var strongest = TextBackdropNeed.Plain;
        foreach (var scene in input.Scenes.Where(s => s.Image.Length > 0))
        {
            // The images lie in the project folder (and its public/), not in the work folder itself: until 0.1.29 every sample failed.
            var file = Path.Combine(layout.Project(work), scene.Image);
            try
            {
                var frames = await media.SampleAsync(file, [0], FrameRegion.Whole, cancellationToken).ConfigureAwait(false);
                if (frames.Count > 0 && frames[0] is { } frame)
                {
                    var need = backdrop.Need(backdrop.Measure(frame, style.Colors.Text));
                    strongest = need > strongest ? need : strongest;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Scene {Number}'s image could not be measured for readable text", scene.Number);
            }
        }

        style.OutlineBoost = backdrop.Boost(strongest);
        logger.LogInformation("On-screen text over the scene images: {Need} (outline boost {Boost})", strongest, style.OutlineBoost);
    }
}
