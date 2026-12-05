namespace TMConcept.Core.Images;

/// <summary>
/// The part of a text layer that does not depend on the drawing library (plan 0.1.93): the request is checked, the output's folder made, and
/// every size is a share of the picture (font, stroke, shadow, margins), so a 1080×1920 cover and a 1920×1080 one look alike and a larger
/// picture is the same layout scaled. A drawing library adds only the drawing (<see cref="DrawAsync"/>).
/// </summary>
public abstract class TextLayerRendererBase : ITextLayerRenderer
{
    /// <summary>The largest font size as a share of the picture's shorter side.</summary>
    public const float FontShare = 0.15f;

    /// <summary>The width the words may take, as a share of the picture's width.</summary>
    public const float WidthShare = 0.88f;

    /// <summary>The stroke around the letters as a share of the font size.</summary>
    public const float StrokeShare = 0.12f;

    /// <summary>The shadow's offset as a share of the font size.</summary>
    public const float ShadowShare = 0.05f;

    /// <summary>The most lines a text layer has.</summary>
    public const int LinesMax = 2;

    // The middle of each band as a share of the height (data, not a branch per zone; TextLayerTests checks every zone has its line).
    private static readonly IReadOnlyDictionary<TextZone, float> Middles = new Dictionary<TextZone, float>
    {
        [TextZone.Top] = 0.18f,
        [TextZone.Center] = 0.5f,
        [TextZone.Bottom] = 0.8f,
    };

    /// <inheritdoc />
    public Task RenderAsync(TextLayerRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Text);
        ArgumentOutOfRangeException.ThrowIfLessThan(request.Width, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(request.Height, 2);
        if (!File.Exists(request.Background))
        {
            throw new FileNotFoundException("The picture under the text layer is missing.", request.Background);
        }

        if (Path.GetDirectoryName(Path.GetFullPath(request.Output)) is { } folder)
        {
            Directory.CreateDirectory(folder);
        }

        return DrawAsync(request, cancellationToken);
    }

    /// <summary>The middle of <paramref name="zone"/>'s band in pixels for a picture <paramref name="height"/> tall.</summary>
    public static float Middle(TextZone zone, int height) =>
        Middles.TryGetValue(zone, out var share) ? share * height : throw new ArgumentOutOfRangeException(nameof(zone), zone, "Unknown text zone.");

    /// <summary>The largest font size for a <paramref name="width"/>×<paramref name="height"/> picture.</summary>
    public static float FontSize(int width, int height) => Math.Min(width, height) * FontShare;

    /// <summary>
    /// The words on one line when it is at most <paramref name="room"/> wide, else split into <see cref="LinesMax"/> lines whose wider line
    /// is the narrowest (<paramref name="measure"/> gives a line's width at the size <paramref name="room"/> is measured in). A text that
    /// is still too wide is made smaller by the drawing (<see cref="Fit"/>), never cut.
    /// </summary>
    public static IReadOnlyList<string> Lines(string text, Func<string, float> measure, float room)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        IReadOnlyList<string> best = [string.Join(' ', words)];
        var widest = measure(best[0]);
        if (widest <= room)
        {
            return best;
        }

        for (var cut = 1; cut < words.Length; cut++)
        {
            IReadOnlyList<string> lines = [string.Join(' ', words[..cut]), string.Join(' ', words[cut..])];
            var width = lines.Max(measure);
            if (width < widest)
            {
                (best, widest) = (lines, width);
            }
        }

        return best;
    }

    /// <summary>The font size at which lines <paramref name="widest"/> wide at <paramref name="size"/> fit in <paramref name="room"/>.</summary>
    public static float Fit(float size, float widest, float room) => widest <= room || widest <= 0 ? size : size * room / widest;

    /// <summary>Draws the checked request (the output's folder exists).</summary>
    protected abstract Task DrawAsync(TextLayerRequest request, CancellationToken cancellationToken);
}
