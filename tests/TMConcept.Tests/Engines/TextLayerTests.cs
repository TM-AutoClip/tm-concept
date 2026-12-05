using Shouldly;
using SkiaSharp;
using TMConcept.Core.Images;
using TMConcept.Core.Styles;
using TMConcept.Engines.Images;

namespace TMConcept.Tests.Engines;

/// <summary>
/// Plan 0.1.93: the program writes the cover's words over the model's picture (<see cref="SkiaTextLayerRenderer"/>): at the cover's size
/// (1080×1920 tall, 1920×1080 wide), with the Turkish letters drawn from the program's own font (compared as images: "ş" is not "s"), in
/// the band asked for, on one line or two, sized from the picture. A Russian hook is written in a font that draws Cyrillic (the cover font
/// does not: <see cref="IStyleResolver.CoverFont"/>), never as empty boxes.
/// </summary>
public sealed class TextLayerTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static SkiaTextLayerRenderer Renderer() => new(new VideoFontFiles(), Styled.Resolver);

    /// <summary>A flat dark picture of <paramref name="width"/>×<paramref name="height"/> as a PNG.</summary>
    internal static string Picture(string folder, int width, int height, SKColor? color = null)
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".png");
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(color ?? new SKColor(30, 40, 60));
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var output = File.Create(file);
        data.SaveTo(output);
        return file;
    }

    private static async Task<SKBitmap> DrawAsync(string folder, string text, int width = 1080, int height = 1920, TextZone zone = TextZone.Top,
        string language = "tr")
    {
        var output = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".jpg");
        await Renderer().RenderAsync(new TextLayerRequest(Picture(folder, 540, 540), output, width, height, text, zone, language), None);
        return SKBitmap.Decode(output).ShouldNotBeNull();
    }

    /// <summary>Pixels that differ clearly between two pictures of the same size.</summary>
    private static int Differing(SKBitmap a, SKBitmap b)
    {
        a.Width.ShouldBe(b.Width);
        a.Height.ShouldBe(b.Height);
        var count = 0;
        for (var y = 0; y < a.Height; y += 2)
        {
            for (var x = 0; x < a.Width; x += 2)
            {
                var (p, q) = (a.GetPixel(x, y), b.GetPixel(x, y));
                if (Math.Abs(p.Red - q.Red) + Math.Abs(p.Green - q.Green) + Math.Abs(p.Blue - q.Blue) > 90)
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>The share of the white letters' pixels in the top, middle and bottom third.</summary>
    private static (double Top, double Middle, double Bottom) Thirds(SKBitmap picture)
    {
        var rows = new double[3];
        for (var y = 0; y < picture.Height; y += 2)
        {
            for (var x = 0; x < picture.Width; x += 2)
            {
                if (picture.GetPixel(x, y) is { Red: > 200, Green: > 200, Blue: > 200 })
                {
                    rows[Math.Min(2, y * 3 / picture.Height)]++;
                }
            }
        }

        var all = rows.Sum();
        all.ShouldBeGreaterThan(0, "the words were drawn");
        return (rows[0] / all, rows[1] / all, rows[2] / all);
    }

    [Fact]
    public void TheCoverFontCarriesEveryTurkishLetter()
    {
        using var typeface = Renderer().Typeface("tr");
        using var font = new SKFont(typeface);
        font.ContainsGlyphs("çğıİöşüÇĞÖŞÜ").ShouldBeTrue("no letter of the hook may fall back to an empty box");
        typeface.FamilyName.ShouldBe("Anton", "a Latin hook keeps the cover's display face");
    }

    [Fact]
    public async Task ARussianHookIsWrittenInAFontThatDrawsCyrillic()
    {
        Styled.Resolver.CoverFont("tr").Id.ShouldBe(VideoFonts.CoverId);
        Styled.Resolver.CoverFont("ru").Cyrillic.ShouldBeTrue("the cover font has no Cyrillic: a Russian cover falls back");
        using (var typeface = Renderer().Typeface("ru"))
        using (var font = new SKFont(typeface))
        {
            font.ContainsGlyphs("ПожарвгаваниЖШЩЫЁ").ShouldBeTrue("every letter of a Russian hook has its own glyph");
        }

        var folder = TestFolders.New("cover-");
        using var first = await DrawAsync(folder, "КАЖАК", language: "ru");
        using var other = await DrawAsync(folder, "КАШАК", language: "ru");
        Differing(first, other).ShouldBeGreaterThan(20, "\"Ж\" and \"Ш\" are drawn as themselves, not as the same empty box");
    }

    [Theory]
    [InlineData(1080, 1920)]
    [InlineData(1920, 1080)]
    public async Task TheCoverHasTheSizeAskedForWhateverThePictureSize(int width, int height)
    {
        var folder = TestFolders.New("cover-");
        using var cover = await DrawAsync(folder, "BİZANS DÜŞTÜ", width, height);

        cover.Width.ShouldBe(width);
        cover.Height.ShouldBe(height);
    }

    [Theory]
    [InlineData("ş", "s")]
    [InlineData("ğ", "g")]
    [InlineData("ı", "i")]
    [InlineData("İ", "I")]
    [InlineData("Ş", "S")]
    public async Task TurkishLettersAreDrawnAsThemselves(string turkish, string plain)
    {
        var folder = TestFolders.New("cover-");
        using var first = await DrawAsync(folder, "KA" + turkish + "AK");
        using var again = await DrawAsync(folder, "KA" + turkish + "AK");
        using var other = await DrawAsync(folder, "KA" + plain + "AK");

        Differing(first, again).ShouldBe(0, "the same words are drawn the same way (the comparison means something)");
        Differing(first, other).ShouldBeGreaterThan(20, $"\"{turkish}\" is drawn with its own mark, not as \"{plain}\"");
    }

    [Theory]
    [InlineData(TextZone.Top)]
    [InlineData(TextZone.Center)]
    [InlineData(TextZone.Bottom)]
    public async Task TheWordsGoInTheBandAskedFor(TextZone zone)
    {
        var folder = TestFolders.New("cover-");
        using var cover = await DrawAsync(folder, "IŞIK", zone: zone);
        var (top, middle, bottom) = Thirds(cover);

        new Dictionary<TextZone, double> { [TextZone.Top] = top, [TextZone.Center] = middle, [TextZone.Bottom] = bottom }[zone]
            .ShouldBeGreaterThan(0.8, $"the words of {zone} are in its third");
    }

    [Fact]
    public void ALongHookTakesTwoLinesAndShrinksOnlyWhenTwoLinesDoNotFit()
    {
        static float Measure(string line) => line.Length * 10f;

        TextLayerRendererBase.Lines("KISA", Measure, 100).ShouldBe(["KISA"]);
        TextLayerRendererBase.Lines("BİZANS'IN SON GECESİ", Measure, 100).ShouldBe(["BİZANS'IN", "SON GECESİ"], "the narrowest split");
        TextLayerRendererBase.Fit(100, 80, 100).ShouldBe(100);
        TextLayerRendererBase.Fit(100, 200, 100).ShouldBe(50);
    }

    [Fact]
    public void EveryBandHasItsPlaceAndTheSizesFollowThePicture()
    {
        Enum.GetValues<TextZone>().Select(z => TextLayerRendererBase.Middle(z, 1000)).ShouldBe([180f, 500f, 800f]);
        TextLayerRendererBase.FontSize(1080, 1920).ShouldBe(TextLayerRendererBase.FontSize(1920, 1080), "the shorter side decides");
        TextLayerRendererBase.FontSize(2160, 3840).ShouldBe(2 * TextLayerRendererBase.FontSize(1080, 1920), "the same layout at twice the size");
    }
}
