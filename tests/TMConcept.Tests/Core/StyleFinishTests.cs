using System.Text.Json;
using Shouldly;
using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;

namespace TMConcept.Tests.Core;

/// <summary>
/// 0.1.43 (F12): every drawing style has its known pitfalls and its finishing layer; the scene plan prompt lists the chosen style's
/// pitfalls; the layer reaches the drawer only when the template has it on (a template saved before has it off and draws no canvas); the
/// same seed gives the same layer.
/// </summary>
public sealed class StyleFinishTests
{
    private static readonly IReadOnlyList<PlanScene> Scenes = [new PlanScene(1, 6, "a map of the route", ["The caravan leaves Bukhara."], string.Empty)];

    [Fact]
    public void EveryStyleHasTwoToFourPitfallsAndAFinishingLayer()
    {
        Styled.DrawStyleCatalog.Choosable.Count().ShouldBe(14, "0.1.51: pixel art is the 14th look");
        foreach (var definition in Styled.DrawStyleCatalog.Choosable)
        {
            definition.Pitfalls.Count.ShouldBeInRange(2, 4, definition.Key);
            definition.Pitfalls.ShouldAllBe(p => p.Trim().Length > 10 && p.Length <= 200);
            definition.Finish.IsEmpty.ShouldBe(definition.Style == DrawStyle.PixelArt, definition.Key + ": pixel art alone has no finishing layer");
            new[] { definition.Finish.Tooth, definition.Finish.Grain, definition.Finish.Vignette, definition.Finish.Bloom, definition.Finish.Shadow,
                definition.Finish.Boil }.ShouldAllBe(v => v >= 0 && v <= 1);
        }

        var auto = Styled.DrawStyleCatalog.Of(DrawStyle.Auto);
        auto.Pitfalls.ShouldBeEmpty("the AI choice has no look of its own");
        auto.Finish.IsEmpty.ShouldBeTrue();
        Styled.DrawStyleCatalog.Of(DrawStyle.PaperCut).Finish.Effects.ShouldContain("shadow");
        Styled.DrawStyleCatalog.Of(DrawStyle.PaperCut).Finish.Effects.ShouldContain("boil");
        Styled.DrawStyleCatalog.Of(DrawStyle.Neon).Finish.Effects.ShouldContain("bloom");
        Styled.DrawStyleCatalog.Of(DrawStyle.PencilSketch).Finish.Effects.ShouldContain("tooth");
    }

    [Fact]
    public void ThePlanPromptListsTheChosenStylesPitfallsOnly()
    {
        var terminal = Styled.PlanPrompt.User("Silk Road", "en", Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.Terminal), Scenes);
        terminal.ShouldContain("Known pitfalls of this look");
        foreach (var pitfall in Styled.DrawStyleCatalog.Of(DrawStyle.Terminal).Pitfalls)
        {
            terminal.ShouldContain(pitfall);
        }

        foreach (var pitfall in Styled.DrawStyleCatalog.Of(DrawStyle.Neon).Pitfalls)
        {
            terminal.ShouldNotContain(pitfall);
        }

        Styled.PlanPrompt.User("Silk Road", "en", Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.Auto), Scenes).ShouldNotContain("Known pitfalls");
        Styled.PlanPrompt.User("Silk Road", "en", null, Scenes).ShouldNotContain("Known pitfalls");
        PlanPrompt.Version.ShouldBe("10", "3: transitions and eases; 4: the style's pitfalls; 5: a reference video's targets and emphasis moments; 6: the look's scene guidance; 7: the frame, historical maps; 8: the content kind's part; 9: a long video's length line and plan parts; 10: generated music's model guide and the whole piece");
    }

    [Fact]
    public void WithFinishingOffTheInputHasNoLayerAndTheDrawerNoCanvas()
    {
        var off = Input();
        Styled.Render.Apply(off, Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.PaperCut));
        off.Style.ShouldNotBeNull().Finish.ShouldBeNull("a template saved before has finishing off");
        RenderInputBuilder.ToJson(off).ShouldNotContain("\"finish\"");

        new VideoLook().Finish.ShouldBeTrue("28 Nov 2026: a profile's look has finishing on by default (the choice of the video page)");

        var on = Input();
        Styled.Render.Apply(on, Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.PaperCut, finish: true));
        var layer = on.Style.ShouldNotBeNull().Finish.ShouldNotBeNull();
        layer.Shadow.ShouldBe(1);
        layer.Steps.Count.ShouldBe(RenderFinishBuilder.BoilSteps * 2);
        RenderInputBuilder.ToJson(on).ShouldContain("\"finish\"");

        var auto = Input();
        Styled.Render.Apply(auto, Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.Auto, finish: true));
        auto.Style.ShouldNotBeNull().Finish.ShouldBeNull("no preset chosen, no look to finish");

        // The drawer makes its one finishing canvas inside finishLayer, which runs only when the input carries style.finish; the only other
        // canvas is pixel art's ground (0.1.51), made only when the input carries style.pixel.
        var code = new PlanDrawer().Code;
        code.ShouldContain("var finish = style.finish || null;");
        code.ShouldContain("if (finish) finishLayer();");
        var canvas = code.IndexOf("el(\"canvas\"", StringComparison.Ordinal);
        canvas.ShouldBeGreaterThan(code.IndexOf("function finishLayer()", StringComparison.Ordinal));
        var ground = code.IndexOf("el(\"canvas\"", canvas + 1, StringComparison.Ordinal);
        ground.ShouldBeGreaterThan(code.IndexOf("function pixelGround(", StringComparison.Ordinal), "one finishing canvas, then pixel art's ground");
        code.IndexOf("el(\"canvas\"", ground + 1, StringComparison.Ordinal).ShouldBe(-1);
        code.Split("finishLayer()").Length.ShouldBe(3, "defined once, called once");
        code.ShouldNotContain("camera.style.translate", Case.Sensitive, "GSAP folds a CSS translate on an element it tweens into its own transform");
        code.ShouldContain("p.svg.style.translate = shift;");
        code.ShouldContain("p.overlay.style.translate = shift;");
        new PlanDrawer().IsDrawer(code).ShouldBeTrue("the drawer's first line stays the same, so kept videos are drawn again by it");
    }

    [Fact]
    public void TheSameSeedGivesTheSameLayer()
    {
        var finish = Styled.DrawStyleCatalog.Of(DrawStyle.PaperCut).Finish;
        var a = RenderFinishBuilder.Build(finish, "paper-cut|Silk Road").ShouldNotBeNull();
        var b = RenderFinishBuilder.Build(finish, "paper-cut|Silk Road").ShouldNotBeNull();
        var c = RenderFinishBuilder.Build(finish, "paper-cut|Byzantium").ShouldNotBeNull();
        JsonSerializer.Serialize(a, CoreJsonContext.Default.RenderFinish).ShouldBe(JsonSerializer.Serialize(b, CoreJsonContext.Default.RenderFinish));
        a.Seed.ShouldBe(RenderFinishBuilder.Seed("paper-cut|Silk Road"));
        a.Seed.ShouldNotBe(c.Seed);
        a.Steps.ShouldNotBe(c.Steps);
        a.Steps.ShouldAllBe(v => v >= -1 && v <= 1);
        a.Seed.ShouldBeGreaterThan(0);
        RenderFinishBuilder.Seed(string.Empty).ShouldBeGreaterThan(0);

        var first = Input();
        var second = Input();
        var style = Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.Watercolor, finish: true);
        Styled.Render.Apply(first, style);
        Styled.Render.Apply(second, style);
        RenderInputBuilder.ToJson(first).ShouldBe(RenderInputBuilder.ToJson(second), "the same video gets the same layer");
        first.Style!.Finish!.Steps.ShouldBeEmpty("watercolour has no boil");
        RenderFinishBuilder.Build(StyleFinish.None, "x").ShouldBeNull();
    }

    private static RenderInput Input() => new() { Title = "Silk Road", Language = "en", Width = 1920, Height = 1080, Fps = 30, DurationSeconds = 6 };
}
