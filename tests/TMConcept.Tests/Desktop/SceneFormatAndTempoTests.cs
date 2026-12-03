using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The scene format, the plan's rules and prompt parts, the render layers and the tempo and motion catalogs from DI (S6 of the code layout
/// report, B20 + B16): one profile per tempo and motion, every value the app stores has one, the parts and rules run in the order the static
/// lists had, and the app's DI gives the same texts as the tests' helpers.
/// </summary>
public sealed class SceneFormatAndTempoTests
{
    [AvaloniaFact]
    public void EveryTempoAndMotionHasOneProfileInTheApp()
    {
        using var h = new DesktopHarness();
        var tempos = h.Get<ITempoCatalog>();
        tempos.All.Select(t => t.Kind).ShouldBe(Enum.GetValues<NarrationTempo>(), "one class per stored tempo, in the enum's order");
        var motions = h.Get<IMotionCatalog>();
        motions.All.Select(m => m.Kind).ShouldBe(Enum.GetValues<MotionIntensity>(), "one class per stored motion, in the enum's order");
        tempos.Of((NarrationTempo)99).Kind.ShouldBe(ITempoCatalog.DefaultTempo, "an unknown value reads as natural");
        motions.Of((MotionIntensity)99).Kind.ShouldBe(IMotionCatalog.DefaultMotion, "an unknown value reads as normal");
        tempos.Of((ITempoSettings?)null).Kind.ShouldBe(NarrationTempo.Natural, "a video without settings is natural");
        motions.All.Select(m => m.Token).ShouldBe(["calm", "normal", "lively"]);
    }

    [Fact]
    public void EachTempoKeepsTheNumbersItsSwitchesHad()
    {
        var tight = Styled.Tempos.Of(NarrationTempo.Tight);
        var natural = Styled.Tempos.Of(NarrationTempo.Natural);
        var relaxed = Styled.Tempos.Of(NarrationTempo.Relaxed);
        (tight.MusicTag, natural.MusicTag, relaxed.MusicTag).ShouldBe(("fast", "medium", "slow"));
        (tight.DefaultMood, natural.DefaultMood, relaxed.DefaultMood).ShouldBe(("uplifting", "uplifting", "calm"));
        (tight.Energy, natural.Energy, relaxed.Energy).ShouldBe((TransitionEnergy.High, TransitionEnergy.Medium, TransitionEnergy.Calm));
        (tight.BeatTolerance, natural.BeatTolerance, relaxed.BeatTolerance).ShouldBe((0.12, 0.25, 0.35));
        (tight.PromptWord, natural.PromptWord, relaxed.PromptWord).ShouldBe(("tight", "natural", "relaxed"));
        (tight.RuleName, relaxed.RuleName).ShouldBe(("the tight tempo", "the relaxed tempo"));
        (tight.ChecksTooFew, tight.ChecksTooMany, natural.ChecksTooFew, natural.ChecksTooMany, relaxed.ChecksTooFew, relaxed.ChecksTooMany)
            .ShouldBe((true, false, false, false, false, true));
        (tight.DriftsAlong, natural.DriftsAlong, relaxed.DriftsAlong).ShouldBe((true, false, false));
        (tight.EaseFamily, tight.InEaseFamily, natural.EaseFamily, natural.InEaseFamily, relaxed.EaseFamily, relaxed.InEaseFamily)
            .ShouldBe(("expo", "power3", "power2", "power2", "sine", "sine"));
    }

    [Fact]
    public void AMotionContradictsOnlyTheTempoItAlwaysDid()
    {
        foreach (var motion in Styled.Motions.All)
        {
            foreach (var tempo in Styled.Tempos.All)
            {
                var contradicted = (motion.Kind, tempo.Kind) is (MotionIntensity.Calm, NarrationTempo.Tight) or (MotionIntensity.Lively, NarrationTempo.Relaxed);
                motion.AllowsTargetsOf(tempo).ShouldBe(!contradicted, $"{motion.Kind} with {tempo.Kind}");
            }
        }
    }

    [Fact]
    public void AReferenceSetsTheNearestTempoAndTheTemplateOtherwise()
    {
        var template = new VideoStyle { Name = "T", Production = { Tempo = NarrationTempo.Relaxed } };
        Styled.Tempos.Of(Styled.Of(template)).Kind.ShouldBe(NarrationTempo.Relaxed);
        Styled.Tempos.Of(Styled.Of(template, reference: new TMConcept.Core.References.ReferenceTempoProfile { CutsPer10Seconds = 9 })).Kind
            .ShouldBe(NarrationTempo.Tight);
        Styled.Tempos.Nearest(3).Kind.ShouldBe(NarrationTempo.Natural);
        Styled.Tempos.Nearest(1.2).Kind.ShouldBe(NarrationTempo.Relaxed);
    }

    [AvaloniaFact]
    public void TheAppsPlanPromptRulesAndLayersAreTheOnesTheTestsUse()
    {
        using var h = new DesktopHarness();
        var prompt = h.Get<IPlanPrompt>();
        foreach (var motion in Enum.GetValues<MotionIntensity>())
        {
            foreach (var tempo in Enum.GetValues<NarrationTempo>())
            {
                foreach (var music in new[] { false, true })
                {
                    prompt.System(new PlanPromptContext(Styled.Motions.Of(motion), Styled.Tempos.Of(tempo), [], null, null, music))
                        .ShouldBe(Styled.PlanSystem(motion, tempo, music: music));
                }
            }
        }

        var system = Styled.PlanSystem(MotionIntensity.Normal);
        system.ShouldStartWith("You plan an animated explainer video");
        system.IndexOf("Motion: normal", StringComparison.Ordinal).ShouldBeLessThan(system.IndexOf("Transitions:", StringComparison.Ordinal));
        system.ShouldEndWith("Return only JSON.");

        h.Get<IPlanReader>().Rules.Select(r => r.GetType()).ShouldBe(Styled.PlanReader.Rules.Select(r => r.GetType()));
        h.Get<IEnumerable<IRenderStyleContributor>>().OrderBy(c => c.Order).Select(c => c.GetType())
            .ShouldBe([typeof(FinishLayerContributor), typeof(PixelLayerContributor)]);
    }

    [AvaloniaFact]
    public void TheScenesAreReadTheSameWayEverywhere()
    {
        using var h = new DesktopHarness();
        var format = h.Get<ISceneFormat>();
        const string script = "[on screen: a map]\nThe road starts here.\n[sert geçiş]\n[on screen: a castle]\nThe walls rise.";
        var split = format.Split(script);
        split.Scenes.Select(s => s.Visual).ShouldBe(["a map", "a castle"]);
        split.Scenes[1].Transition.ShouldBe(SceneTransitions.Cut);
        format.IsSceneLine("[on screen: a map]").ShouldBeTrue();
        format.IsSceneLine("[pause 1 s]").ShouldBeFalse("a placeholder is not a scene");
        format.Check(script, "en", 10).ShouldBe(Styled.SceneFormat.Check(script, "en", 10));
    }
}
