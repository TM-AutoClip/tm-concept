using SkiaSharp;
using TMConcept.Core.Images;
using TMConcept.Core.Styles;

namespace TMConcept.Engines.Images;

/// <summary>
/// <see cref="ITextLayerRenderer"/> with SkiaSharp (plan 0.1.93), the image library the app already ships with Avalonia. The picture is
/// scaled to fill the cover and cut in the middle; the words are written in the cover font of the request's language
/// (<see cref="IStyleResolver.CoverFont"/>: SIL Open Font License, carried in the program, with every Turkish letter ç ğ ı İ ö ş ü, and a
/// font that draws Cyrillic for a Russian video), white with a dark stroke and a soft shadow, on one line or two, centred in the band of the
/// request; every size is a share of the picture (<see cref="TextLayerRendererBase"/>). The result is a JPEG.
/// </summary>
public sealed class SkiaTextLayerRenderer(IVideoFontFiles fonts, IStyleResolver styles) : TextLayerRendererBase
{
    /// <summary>The JPEG quality of the cover.</summary>
    public const int Quality = 92;

    /// <summary>The line height as a share of the font size.</summary>
    private const float LineShare = 1.08f;

    /// <inheritdoc />
    protected override Task DrawAsync(TextLayerRequest request, CancellationToken cancellationToken) => Task.Run(() => Draw(request), cancellationToken);

    /// <summary>The cover font of <paramref name="language"/> as a typeface (the caller disposes it).</summary>
    internal SKTypeface Typeface(string language)
    {
        var file = styles.CoverFont(language).RegularFile;
        using var stream = fonts.Open(file);
        using var data = SKData.Create(stream);
        return SKTypeface.FromData(data) ?? throw new InvalidOperationException($"The cover font '{file}' could not be read.");
    }

    private void Draw(TextLayerRequest request)
    {
        var (width, height) = (request.Width, request.Height);
        using var background = SKBitmap.Decode(request.Background) ?? throw new InvalidDataException("The cover picture could not be read.");
        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul))
            ?? throw new InvalidOperationException("No drawing surface for the cover.");
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Black);

        // Fill the cover: the larger scale of the two sides, the overflow cut evenly on both ends.
        var scale = Math.Max(width / (float)background.Width, height / (float)background.Height);
        var (drawnWidth, drawnHeight) = (background.Width * scale, background.Height * scale);
        using (var picture = SKImage.FromBitmap(background))
        {
            canvas.DrawImage(picture, SKRect.Create((width - drawnWidth) / 2, (height - drawnHeight) / 2, drawnWidth, drawnHeight),
                new SKSamplingOptions(SKCubicResampler.Mitchell));
        }

        using var typeface = Typeface(request.Language);
        using var font = new SKFont(typeface, FontSize(width, height)) { Subpixel = true, Edging = SKFontEdging.Antialias };
        var room = width * WidthShare;
        var lines = Lines(request.Text, l => font.MeasureText(l), room);
        font.Size = Fit(font.Size, lines.Max(l => font.MeasureText(l)), room);
        var lineHeight = font.Size * LineShare;
        var metrics = font.Metrics;
        var glyphs = metrics.Descent - metrics.Ascent;

        // The block is centred on the band's middle and kept inside the picture with a margin of half a line.
        var top = Math.Clamp(Middle(request.Zone, height) - (lineHeight * lines.Count / 2), lineHeight / 2, height - (lineHeight * (lines.Count + 0.5f)));
        using var shadow = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(0, 0, 0, 170),
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, font.Size * ShadowShare),
        };
        using var stroke = new SKPaint
        {
            IsAntialias = true,
            Color = SKColors.Black,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = font.Size * StrokeShare,
            StrokeJoin = SKStrokeJoin.Round,
        };
        using var fill = new SKPaint { IsAntialias = true, Color = SKColors.White, Style = SKPaintStyle.Fill };
        var offset = font.Size * ShadowShare;
        for (var i = 0; i < lines.Count; i++)
        {
            var baseline = top + (lineHeight * i) + ((lineHeight - glyphs) / 2) - metrics.Ascent;
            canvas.DrawText(lines[i], (width / 2f) + offset, baseline + offset, SKTextAlign.Center, font, shadow);
            canvas.DrawText(lines[i], width / 2f, baseline, SKTextAlign.Center, font, stroke);
            canvas.DrawText(lines[i], width / 2f, baseline, SKTextAlign.Center, font, fill);
        }

        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Jpeg, Quality) ?? throw new InvalidOperationException("The cover could not be encoded.");
        using var output = File.Create(request.Output);
        encoded.SaveTo(output);
    }
}
