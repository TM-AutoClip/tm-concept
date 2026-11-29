using TMConcept.Core.Styles;

namespace TMConcept.Core.Render;

/// <summary>
/// The pixel layer of a video drawn in pixel art (F13, 0.1.51, <see cref="RenderPixel"/>): the buffer's size by the frame's orientation and a
/// colour ramp for every palette colour (<see cref="RenderPixelBuilder"/>). None for every style without a pixel grid (<see cref="DrawStyleDefinition.PixelGrid"/>: pixel art)
/// (whatever its finishing: pixel art has none).
/// </summary>
public sealed class PixelLayerContributor(IDrawStyleCatalog styles) : IRenderStyleContributor
{
    /// <inheritdoc />
    public int Order => 20;

    /// <inheritdoc />
    public void Contribute(RenderInput input, IVideoSettings settings)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(settings);
        if (input.Style is not { } style)
        {
            return;
        }

        style.Pixel = styles.Of(settings.DrawStyle).PixelGrid ? RenderPixelBuilder.Of(style.Colors, input.Width, input.Height) : null;
    }
}
