using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Engines;
using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Engines.Components;
using TMConcept.Engines.Engines;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The scene transitions, drawing styles and engine dialects (S7 of the code layout report, B17 + B18 + B21): one class per transition and
/// engine dialect, the app's DI has them all, what used to be a switch on a name or a kind is the same as before, and the template helpers
/// written into an engine project are the same text as when they were strings in C#.
/// </summary>
public sealed class TransitionStyleDialectTests
{
    [AvaloniaFact]
    public void TheAppHasEveryTransitionAndEveryEnginesDialect()
    {
        using var h = new DesktopHarness();
        var transitions = h.Get<ITransitionCatalog>();
        transitions.All.Select(t => t.Family).ShouldBe(
            ["cut", "crossfade", "blur-dissolve", "slide", "wipe", "push", "zoom-through", "dissolve", "iris", "blocks"],
            "the catalog order the plan prompt listed before S7");
        transitions.All.Where(t => t.StyleOnly).Select(t => t.Family).ShouldBe(["dissolve", "iris", "blocks"]);
        transitions.All.Where(t => t.Directional).Select(t => t.Family).ShouldBe(["slide", "wipe", "push", "blocks"]);
        var engines = h.Get<IEnumerable<IVideoEngine>>().ToList();
        engines.Select(e => e.Dialect.Kind).Order().ToArray().ShouldBe(Enum.GetValues<EngineKind>(), "one dialect per engine kind");
        engines.ShouldAllBe(e => e.Kind == e.Dialect.Kind, "an engine's kind is its dialect's");
        h.Get<ILookResolver>().Effective(null).ModelChooses.ShouldBeTrue("a video without settings has a look chosen per video");
    }

    [Fact]
    public void EveryEnergyKeepsItsDefaultAndItsLengths()
    {
        var catalog = Styled.Transitions;
        catalog.DefaultFamily(TransitionEnergy.Calm, []).ShouldBe(SceneTransitions.Crossfade);
        catalog.DefaultFamily(TransitionEnergy.Medium, []).ShouldBe(SceneTransitions.Slide);
        catalog.DefaultFamily(TransitionEnergy.High, []).ShouldBe(SceneTransitions.Push);
        foreach (var energy in Enum.GetValues<TransitionEnergy>())
        {
            catalog.All.Count(t => t.DefaultAt.Contains(energy)).ShouldBe(1, $"one default at {energy}");
            catalog.Seconds(SceneTransitions.Cut, energy).ShouldBe(0);
            catalog.Seconds(SceneTransitions.ZoomThrough, energy).ShouldBe(SceneTransitions.ZoomThroughSeconds);
            catalog.Seconds("spin", energy).ShouldBe(catalog.Seconds(catalog.DefaultFamily(energy, []), energy), "an unknown family lasts the energy's length");
        }

        catalog.Seconds(SceneTransitions.Crossfade, TransitionEnergy.Calm).ShouldBe(SceneTransitions.CalmSeconds);
        catalog.Seconds(SceneTransitions.Wipe, TransitionEnergy.Medium).ShouldBe(SceneTransitions.MediumSeconds);
        catalog.Seconds(SceneTransitions.Iris, TransitionEnergy.High).ShouldBe(SceneTransitions.HighSeconds);
        catalog.Name(SceneTransitions.Wipe, SceneTransitions.Down).ShouldBe("wipe-down");
        catalog.Name(SceneTransitions.Iris, SceneTransitions.Down).ShouldBe("iris", "a family without direction keeps its name");
        Should.Throw<ArgumentException>(() => new TransitionCatalog([new CutTransition()]), "an energy without a default is refused");
    }

    [Fact]
    public void ThePlaceholdersAreNamedToTheCodeAsBefore()
    {
        var input = new RenderInput
        {
            Title = "t",
            Language = "en",
            Scenes =
            [
                new RenderScene { Number = 1, Visual = "a", Transition = SceneTransitions.Cut },
                new RenderScene { Number = 2, Visual = "b", Transition = SceneTransitions.Cut },
                new RenderScene { Number = 3, Visual = "c", Transition = SceneTransitions.Fade },
                new RenderScene { Number = 4, Visual = "d", Transition = SceneTransitions.None },
            ],
        };
        var lines = Styled.CodePrompt.User(input).Split('\n').Where(l => l.StartsWith("Scene ", StringComparison.Ordinal)).ToList();
        lines.Count.ShouldBe(4);
        lines[1].ShouldEndWith("; hard cut");
        lines[2].ShouldEndWith("; fade");
        lines[3].ShouldEndWith("«d»");
    }

    [Fact]
    public void WhatDiffersBetweenStylesIsTheirOwnData()
    {
        Styled.DrawStyleCatalog.All.Where(d => d.ChosenPerVideo).Select(d => d.Style).ShouldBe([DrawStyle.Auto]);
        Styled.DrawStyleCatalog.All.Where(d => d.HighlightGrows).Select(d => d.Style).Order().ToArray()
            .ShouldBe(new[] { DrawStyle.Auto, DrawStyle.Flat, DrawStyle.Cartoon, DrawStyle.StickFigure, DrawStyle.Infographic }.Order().ToArray(), "the bold looks grow the word");
        Styled.DrawStyleCatalog.All.Where(d => d.HighlightGlows).Select(d => d.Style).Order().ToArray()
            .ShouldBe(new[] { DrawStyle.Neon, DrawStyle.Hologram, DrawStyle.Terminal }.Order().ToArray(), "the glowing looks");
        Styled.DrawStyleCatalog.All.Where(d => d.PixelGrid).Select(d => d.Style).ShouldBe([DrawStyle.PixelArt]);
        Styled.DrawStyleCatalog.Choosable.ShouldNotContain(d => d.ChosenPerVideo);
        Styled.DrawStyleCatalog.FindKey("auto").ShouldBeNull();

        var open = Styled.Looks.Effective(Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.Auto));
        open.ModelChooses.ShouldBeTrue();
        (open.Families.Count, open.Pitfalls.Count, open.SceneGuidance).ShouldBe((0, 0, string.Empty), "nothing of its own until a style is chosen");
        var chosen = Styled.Of(new VideoStyle { Name = "t" }, draw: DrawStyle.Auto).WithRun(new RunLook { Preset = DrawStyle.PixelArt });
        var pixel = Styled.Looks.Effective(chosen);
        pixel.ModelChooses.ShouldBeFalse("the preset the model chose is the look in effect");
        pixel.Families.ShouldBe([SceneTransitions.Dissolve, SceneTransitions.Iris, SceneTransitions.Blocks]);
        Styled.PlanPrompt.ContextOf(chosen, false, 1080, 1920).StyleFamilies.ShouldBe(pixel.Families);
    }

    [Fact]
    public void EachEnginesDialectSaysWhatItsSwitchesSaid()
    {
        Styled.HyperFrames.AllowedImports.ShouldBeEmpty("a plain script");
        Styled.Remotion.AllowedImports.ShouldBe(["remotion", "react", "./input", "./tm"]);
        Styled.Revideo.AllowedImports.ShouldBe(["@revideo/2d", "@revideo/core", "./input", "./tm"]);
        (Styled.HyperFrames.SupportsAppDrawer, Styled.Remotion.SupportsAppDrawer, Styled.Revideo.SupportsAppDrawer).ShouldBe((true, false, false));
        (Styled.HyperFrames.UsesSharedBrowser, Styled.Remotion.UsesSharedBrowser, Styled.Revideo.UsesSharedBrowser).ShouldBe((true, false, true));
        (Styled.HyperFrames.PackageBytes, Styled.Remotion.PackageBytes, Styled.Revideo.PackageBytes).ShouldBe((90_000_000L, 230_000_000L, 160_000_000L));
        Styled.HyperFrames.HelperPrompt.ShouldContain("window.TM");
        Styled.Remotion.HelperPrompt.ShouldContain("TmTitle");
        Styled.Revideo.HelperPrompt.ShouldContain("tmOutline");
        Styled.Revideo.ReadableTextLine.ShouldContain("spread tmOutline(input)");
        Styled.Remotion.ReadableTextLine.ShouldContain("never set text-shadow yourself");
        (Styled.HyperFrames.ColourVariables, Styled.Remotion.ColourVariables).ShouldBe((" or CSS var(--tm-<name>)", string.Empty));
    }

    [AvaloniaFact]
    public void AnEnginesComponentReadsItsDialect()
    {
        using var h = new DesktopHarness();
        foreach (var engine in h.Get<IEnumerable<IVideoEngine>>())
        {
            var component = new EngineComponent(engine);
            component.Uses.Count.ShouldBe(engine.Dialect.UsesSharedBrowser ? 1 : 0, engine.Name);
        }
    }

    [Fact]
    public void TheHelperFilesAreTheSameTextAsBefore()
    {
        TMConcept.Tests.Engines.EnginePages.Helpers.HyperFramesScript.ShouldStartWith("// The app's file (TM Concept): template helpers for scene.js; not changed by the model.\n(function () {");
        TMConcept.Tests.Engines.EnginePages.Helpers.HyperFramesScript.ShouldEndWith("  });\n})();");
        TMConcept.Tests.Engines.EnginePages.Helpers.RemotionHelpers.ShouldStartWith("// The app's file (TM Concept): template helpers for Scene.tsx; not changed by the model.\nimport React from 'react';");
        TMConcept.Tests.Engines.EnginePages.Helpers.RemotionHelpers.ShouldEndWith("};");
        TMConcept.Tests.Engines.EnginePages.Helpers.RevideoHelpers.ShouldStartWith("// The app's file (TM Concept): template helpers for scene.tsx; not changed by the model.\nimport type");
        TMConcept.Tests.Engines.EnginePages.Helpers.RevideoHelpers.ShouldNotContain("\r");
        TMConcept.Tests.Engines.EnginePages.Helpers.RevideoHelpers.ShouldNotEndWith("\n");
    }
}
