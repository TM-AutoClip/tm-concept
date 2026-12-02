using Shouldly;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;
using TMConcept.Core.Subtitles;

namespace TMConcept.Tests.Core;

public sealed class SubtitleTests
{
    private static readonly SubtitleSource[] Scenes =
    [
        new(0, 6000, "In 672 the city was under siege. A strange fire burned the ships on the water, and nobody could put it out."),
        new(6000, 3000, "Its recipe is still a secret."),
    ];

    [Fact]
    public void CuesHaveAtMostTwoShortLinesAndStayInsideTheirScene()
    {
        var cues = SubtitleBuilder.Build(Scenes);

        cues.ShouldNotBeEmpty();
        cues.ShouldAllBe(c => c.Lines.Count <= 2 && c.Lines.All(l => l.Length <= SubtitleBuilder.LineMax));
        cues.Zip(cues.Skip(1)).ShouldAllBe(p => p.First.EndMs <= p.Second.StartMs);
        cues.Where(c => c.StartMs < 6000).ShouldAllBe(c => c.EndMs <= 6000);
        cues.Last().EndMs.ShouldBeLessThanOrEqualTo(9000);
    }

    [Fact]
    public void SrtAndAssAreWellFormed()
    {
        var cues = SubtitleBuilder.Build(Scenes);

        var srt = SubtitleBuilder.Srt(cues);
        srt.ShouldStartWith("1\n00:00:00,000 --> ");
        var ass = SubtitleBuilder.Ass(cues, 1080, 1920, new RenderTheme());
        ass.ShouldContain("PlayResX: 1080");
        ass.ShouldContain("Dialogue: 0,0:00:00.00,");
        ass.ShouldContain("&H00FFFFFF");
    }

    [Theory]
    [InlineData(1080, 1920, 26)]
    [InlineData(720, 1280, 26)]
    [InlineData(1080, 1080, 26)]
    [InlineData(1920, 1080, 42)]
    public void TheLineLengthFitsThePicture(int width, int height, int expected)
    {
        var length = SubtitleBuilder.LineLength(width, height);

        length.ShouldBe(expected);
        var widest = length * SubtitleBuilder.FontSize(width, height) * SubtitleBuilder.CharWidth;
        widest.ShouldBeLessThanOrEqualTo(width - (2 * SubtitleBuilder.SideMargin(width)));
    }

    /// <summary>0.1.14: a vertical video got 42-character lines at a size made for wide video; long lines ran off both sides.</summary>
    [Fact]
    public void AVerticalVideoGetsLinesThatStayInsideIt()
    {
        var scene = new SubtitleSource(0, 9000,
            "Machu Picchu ise Cusco'nun kuzeybatısında, yaklaşık 2400 metre yükseklikte, Urubamba Nehri'nin kıvrıldığı sarp bir sırtta duruyordu.");
        var length = SubtitleBuilder.LineLength(1080, 1920);

        var cues = SubtitleBuilder.Build([scene], length);

        cues.ShouldAllBe(c => c.Lines.Count <= 2 && c.Lines.All(l => l.Length <= length));
        string.Join(' ', cues.SelectMany(c => c.Lines)).ShouldBe(scene.Text);
        var ass = SubtitleBuilder.Ass(cues, 1080, 1920, new RenderTheme());
        ass.ShouldContain("WrapStyle: 0");
        ass.ShouldContain(",54,54,230,1");
    }

    [Fact]
    public void TheNarrationFileListsEveryScene()
    {
        var text = new NarrationScript().Text("Greek fire", "tr", Scenes);

        text.ShouldContain("Sahne 1 (≈ 6.0 sn)");
        text.ShouldContain("Sahne 2 (≈ 3.0 sn)");
    }

    [Fact]
    public void AWavHeaderGivesTheLength()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            const int rate = 24000;
            writer.Write("RIFF"u8);
            writer.Write(36 + (rate * 2));
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(rate * 2);
            writer.Write(new byte[rate * 2]);
        }

        stream.Position = 0;
        new WaveFile().DurationMs(stream).ShouldBe(1000);
    }

    [Fact]
    public void TheCacheKeyChangesWithEveryInput()
    {
        var a = SpeechService.Key("hello", "supertonic", "", "1", 1.0);
        SpeechService.Key("hello", "supertonic", "", "1", 1.0).ShouldBe(a);
        SpeechService.Key("hello", "supertonic", "", "2", 1.0).ShouldNotBe(a);
        SpeechService.Key("hello", "supertonic", "", "1", 1.1).ShouldNotBe(a);
        SpeechService.Key("hello!", "supertonic", "", "1", 1.0).ShouldNotBe(a);
    }
}
