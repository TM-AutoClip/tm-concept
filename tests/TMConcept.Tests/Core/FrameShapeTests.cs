using System.Text.RegularExpressions;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Engines;
using TMConcept.Core.Frames;
using TMConcept.Core.Images;
using TMConcept.Core.Plans;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Subtitles;
using TMConcept.Engines.Engines;

namespace TMConcept.Tests.Core;

/// <summary>
/// 0.1.71 (report "concept-konu-istem-yatay" §5.2 A, C, D, E, G): the drawer reads only helpers tm.js has (plan.js read a "lower" member that
/// never existed, so every map and box layout was NaN), the subtitles' bottom follows the real height of two lines in each shape, and the
/// plan, image, code and concept prompts know the frame's shape; a tall video keeps its numbers.
/// </summary>
public sealed partial class FrameShapeTests
{
    [GeneratedRegex(@"\bTM\.([A-Za-z_]\w*)")]
    private static partial Regex Member();

    [GeneratedRegex(@"window\.TM = Object\.freeze\(\{(?<body>.*?)\n\s*\}\);", RegexOptions.Singleline)]
    private static partial Regex Frozen();

    [GeneratedRegex(@"(?m)^\s*(?<key>[A-Za-z_]\w*)\s*:")]
    private static partial Regex Key();

    /// <summary>The members tm.js gives (the keys of its frozen <c>window.TM</c>).</summary>
    private static HashSet<string> Helpers()
    {
        var frozen = Frozen().Match(TMConcept.Tests.Engines.EnginePages.Helpers.HyperFramesScript);
        frozen.Success.ShouldBeTrue("tm.js ends with window.TM = Object.freeze({...})");
        return Key().Matches(frozen.Groups["body"].Value).Select(m => m.Groups["key"].Value).ToHashSet(StringComparer.Ordinal);
    }

    [Fact]
    public void EveryHelperTheDrawerAndThePromptNameExistsInTmJs()
    {
        var helpers = Helpers();
        helpers.ShouldContain("bottom");
        helpers.ShouldContain("margin");
        var drawer = Member().Matches(new PlanDrawer().Code).Select(m => m.Groups[1].Value).Distinct().ToList();
        drawer.ShouldNotBeEmpty();
        drawer.Where(m => !helpers.Contains(m)).ShouldBeEmpty("plan.js reads only what tm.js gives (a missing one is undefined and the layout NaN)");
        var told = Member().Matches(new HyperFramesDialect().HelperPrompt).Select(m => m.Groups[1].Value).Distinct().ToList();
        told.Where(m => !helpers.Contains(m)).ShouldBeEmpty("the code prompt names only helpers tm.js has");
    }

    [Fact]
    public void TheSubtitlesBottomFollowsTheRealHeightOfTwoLines()
    {
        SubtitleBand.Bottom(1080, 1920).ShouldBe(StyleLayout.SubtitleBottom, "a tall video keeps 22 %");
        SubtitleBand.Bottom(540, 960).ShouldBe(StyleLayout.SubtitleBottom, "a scaled preview keeps it too");
        var wide = SubtitleBand.Bottom(1920, 1080);
        wide.ShouldBe(0.29);

        // The overlay's two lines (12 % margin, text 5.5 % of the shorter side) stay inside the kept band in both shapes.
        foreach (var (w, h) in new[] { (1080, 1920), (1920, 1080) })
        {
            var lines = Math.Round(h * 0.12) + (2 * SubtitleBuilder.FontSize(w, h) * 1.2);
            (SubtitleBand.Bottom(w, h) * h).ShouldBeGreaterThan(lines, $"{w}×{h}");
        }

        SubtitleBand.TextTop(1080, 1920).ShouldBe(0.75);
        SubtitleBand.TextTop(1920, 1080).ShouldBe(0.7);
        (SubtitleBand.TextTop(1920, 1080) + wide).ShouldBeLessThanOrEqualTo(1.0);
    }

    [Fact]
    public void TheRenderInputKeepsTheSubtitlesBottomOfItsShape()
    {
        var style = Styled.Of(new VideoStyle { Name = "t" });
        var tall = new RenderInput { Title = "t", Language = "en", Width = 1080, Height = 1920, Fps = 30, DurationSeconds = 6 };
        var wide = new RenderInput { Title = "t", Language = "en", Width = 1920, Height = 1080, Fps = 30, DurationSeconds = 6 };
        Styled.Render.Apply(tall, style);
        Styled.Render.Apply(wide, style);
        tall.Style!.SafeBottom.ShouldBe(0.22);
        wide.Style!.SafeBottom.ShouldBe(0.29);

        var off = Styled.Of(new VideoStyle { Name = "t", Identity = { Subtitles = false } });
        Styled.Render.Apply(wide, off);
        wide.Style!.SafeBottom.ShouldBe(StyleLayout.SafeMargin, "without subtitles only the safe margin is kept");
    }

    [Fact]
    public void TheShapeOfASizeAndOfAFormat()
    {
        Styled.Frames.Of(1080, 1920).ShouldBeOfType<TMConcept.Core.Frames.PortraitFrame>();
        Styled.Frames.Of(1920, 1080).ShouldBeOfType<TMConcept.Core.Frames.LandscapeFrame>();
        Styled.Frames.Of(VideoFormat.Vertical).Format.ShouldBe(VideoFormat.Vertical);
        Styled.Frames.Of(VideoFormat.Horizontal).Format.ShouldBe(VideoFormat.Horizontal);
        Styled.Frames.Of((VideoFormat)99).Format.ShouldBe(VideoFormat.Vertical, "an unknown format reads as the first shape");
    }

    // 1 Dec 2026 (§36): the format's prompt word, render size and channel name come from its shape, not from ternaries on the format.
    [Fact]
    public void EachShapeGivesItsKeySizeAndName()
    {
        var tall = Styled.Frames.Of(VideoFormat.Vertical);
        var wide = Styled.Frames.Of(VideoFormat.Horizontal);
        tall.Key.ShouldBe("vertical");
        wide.Key.ShouldBe("horizontal");
        tall.Size().ShouldBe((1080, 1920));
        wide.Size().ShouldBe((1920, 1080));
        tall.Size(0.5).ShouldBe((540, 960));
        wide.Size(0.001).ShouldBe((2, 2), "never below two pixels, always even");
        tall.VideoName(turkish: true).ShouldBe("dikey kısa video");
        wide.VideoName(turkish: false).ShouldBe("horizontal video");
        Styled.Guidance.For(new Profile { Name = "p", Format = VideoFormat.Horizontal, TargetSecondsHorizontal = 60 }, null, null,
            TMConcept.Core.ContentKinds.PromptPart.Topics, "en").Frame.ShouldBeSameAs(wide);
    }

    [Theory]
    [InlineData("en", VideoFormat.Horizontal, "horizontal video")]
    [InlineData("en", VideoFormat.Vertical, "vertical short video")]
    public void TheTopicAndConceptPromptsNameTheFormatOfTheGuide(string language, VideoFormat format, string words)
    {
        var profile = new Profile { Name = "p", ContentLanguage = language, Format = format, TargetSecondsVertical = 60, TargetSecondsHorizontal = 60, ConceptText = "Byzantium." };
        var topics = new ConceptPromptBuilder().BuildTopics(new TopicPromptInput(profile, language, string.Empty, PromptMemory.Empty, [], 5,
            Styled.Guidance.For(profile, null, null, TMConcept.Core.ContentKinds.PromptPart.Topics, language)));
        (topics.System + topics.User).ShouldContain(words);
        var concept = new ConceptPromptBuilder().Build(new ConceptPromptInput(profile, PromptMemory.Empty, string.Empty, 2,
            Guide: Styled.Guidance.For(profile, null, null, TMConcept.Core.ContentKinds.PromptPart.Concept, language)));
        (concept.System + concept.User).ShouldContain(words);
    }

    [Fact]
    public void ThePlanPromptKnowsTheFrameAndItsSubtitlesBottom()
    {
        var style = Styled.Of(new VideoStyle { Name = "t" });
        var wide = Styled.PlanPrompt.System(Styled.PlanPrompt.ContextOf(style, false, 1920, 1080));
        var tall = Styled.PlanPrompt.System(Styled.PlanPrompt.ContextOf(style, false, 1080, 1920));
        wide.ShouldContain("Frame: 1920×1080, a wide 16:9 landscape frame. Use the width");
        wide.ShouldContain("no anchor or node lower than y 0.7)");
        tall.ShouldContain("Frame: 1080×1920, a tall 9:16 portrait frame. Stack things top to bottom");
        tall.ShouldContain("no anchor or node lower than y 0.75)");
        tall.ShouldContain("a historical state, empire, tribe or old region is shown with pins", customMessage: "0.1.72: the kind taken from the channel content keeps the maps of the past");
        tall.ShouldContain("(the Ottoman Empire is not today's Turkey)");
        wide.IndexOf("Frame:", StringComparison.Ordinal).ShouldBeLessThan(wide.IndexOf("Motion:", StringComparison.Ordinal), "the frame follows the bases");
        Styled.PlanSystem(MotionIntensity.Normal).ShouldNotContain("Frame:", customMessage: "an unknown frame says nothing");
    }

    [Fact]
    public void AWideFramesBoxesStayAboveItsHigherSubtitles()
    {
        var scenes = new List<PlanScene> { new(1, 8, "v", ["One."], "picture") };
        var plan = new RenderPlan
        {
            Base = PlanBases.Diagram,
            Nodes = [new PlanNode { Id = "low", Label = "Low", X = 0.5, Y = 0.72 }],
        };
        var item = new PlanItem { Scene = 1, Plan = plan };
        var tall = Styled.Check(scenes, [true], subtitles: true);
        var wide = tall with { TextBottom = SubtitleBand.TextTop(1920, 1080) };
        new SubtitleAreaRule().Problems([item], tall).ShouldBeEmpty("0.72 is above a tall video's 0.75");
        new SubtitleAreaRule().Problems([item], wide).ShouldHaveSingleItem().ShouldContain("(y at most 0.7)");

        Styled.PlanReader.Clean([item], [1], [false], 0.7)[0].Plan.Nodes[0].Y.ShouldBe(0.7);
        Styled.PlanReader.Clean([new PlanItem { Scene = 1, Plan = new RenderPlan { Base = PlanBases.Diagram, Nodes = [new PlanNode { Id = "n", Label = "N", X = 0.5, Y = 0.9 }] } }],
            [1], [false])[0].Plan.Nodes[0].Y.ShouldBe(0.75, "a tall video keeps 0.75");
    }

    [Fact]
    public void TheImagePromptComposesForTheFrame()
    {
        var wide = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).User("Byzantium", ["a siege"], frame: Styled.Frames.Of(1920, 1080).ImageLine);
        var tall = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).User("Byzantium", ["a siege"], frame: Styled.Frames.Of(1080, 1920).ImageLine);
        wide.ShouldContain("Every image is a wide 16:9 landscape: compose a wide or establishing shot");
        tall.ShouldContain("Every image is a tall 9:16 portrait: compose one main subject, centred");
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).Repair("Byzantium", ["a siege"], null, ["x"], frame: Styled.Frames.Of(1920, 1080).ImageLine).ShouldContain("wide 16:9 landscape");
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).User("Byzantium", ["a siege"]).ShouldNotContain("Every image is", customMessage: "no frame, no line");
    }

    [Fact]
    public void TheCodePromptLaysScenesOutForTheFrame()
    {
        var wide = new RenderInput { Title = "t", Language = "en", Width = 1920, Height = 1080, Fps = 30, DurationSeconds = 6 };
        var tall = new RenderInput { Title = "t", Language = "en", Width = 1080, Height = 1920, Fps = 30, DurationSeconds = 6 };
        var on = Styled.CodePrompt.User(wide, subtitles: true);
        on.ShouldContain("Frame: 1920×1080, a wide 16:9 landscape frame. Lay each scene out across the width");
        on.ShouldContain("The bottom 29 % of the height belongs to the subtitles");
        Styled.CodePrompt.User(tall, subtitles: true).ShouldContain("The bottom 22 % of the height belongs to the subtitles");
        Styled.CodePrompt.User(wide, subtitles: false).ShouldNotContain("belongs to the subtitles");
        on.IndexOf("Frame:", StringComparison.Ordinal).ShouldBeLessThan(on.IndexOf("Video language:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("tr", VideoFormat.Horizontal, "EKRAN: kare yatay (16:9)")]
    [InlineData("tr", VideoFormat.Vertical, "EKRAN: kare dikey (9:16)")]
    [InlineData("en", VideoFormat.Horizontal, "SCREEN: the frame is wide (16:9)")]
    [InlineData("en", VideoFormat.Vertical, "SCREEN: the frame is tall (9:16)")]
    public void TheConceptPromptsOnScreenLinesFollowTheFormat(string language, VideoFormat format, string line)
    {
        var profile = new Profile { Name = "p", ContentLanguage = language, Format = format, TargetSecondsVertical = 60, TargetSecondsHorizontal = 60, ConceptText = "Byzantium." };

        // The frame comes from the guidance (1 Dec 2026, §36: PromptGuide.Frame), as in every prompt the app builds.
        var guide = Styled.Guidance.For(profile, null, null, TMConcept.Core.ContentKinds.PromptPart.Concept, language);
        var prompt = new ConceptPromptBuilder().Build(new ConceptPromptInput(profile, PromptMemory.Empty, string.Empty, 2, Guide: guide));
        prompt.System.ShouldContain(line, customMessage: "the screen line is in the cached fixed part");
        prompt.System.ShouldNotContain("{screen}");
        var edit = new ConceptPromptBuilder().BuildEdit(new ConceptEditPromptInput(profile, "t", "s", "[on screen: a map] text", "shorter", guide));
        (edit.System + edit.User).ShouldContain(line[..10]);
        (edit.System + edit.User).ShouldNotContain("{screen}");
    }
}
