using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Engines;
using TMConcept.Core.Plans;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The byte-for-byte snapshots of the code prompt and the plan's user text (code layout 2) are built from the tests' own part lists
/// (<see cref="Styled"/>); these tests tie those lists to what the app's container registers (0.1.85 review), so a part the module drops
/// or registers twice changes the prompt sent to the model and fails here.
/// </summary>
public sealed class PromptPartsWiringTests
{
    [AvaloniaFact]
    public void TheAppRegistersTheSamePromptPartsAsTheSnapshotsUse()
    {
        using var h = new DesktopHarness();
        h.Get<IEnumerable<IVideoCodePromptSection>>().OrderBy(s => s.Order).Select(s => s.GetType())
            .ShouldBe(Styled.CodeSections.OrderBy(s => s.Order).Select(s => s.GetType()));
        h.Get<IEnumerable<IVideoCodeUserSection>>().OrderBy(s => s.Order).Select(s => s.GetType())
            .ShouldBe(Styled.CodeUserSections.OrderBy(s => s.Order).Select(s => s.GetType()));
        h.Get<IEnumerable<IPlanUserSection>>().OrderBy(s => s.Order).Select(s => s.GetType())
            .ShouldBe(Styled.PlanUserSections.OrderBy(s => s.Order).Select(s => s.GetType()));

        // Music 4: the plan's system parts too, so the music guide part is the app's (and the plan prompt tests read what the app sends).
        h.Get<IEnumerable<IPlanPromptSection>>().OrderBy(s => s.Order).Select(s => s.GetType())
            .ShouldBe(Styled.PlanSections.OrderBy(s => s.Order).Select(s => s.GetType()));
    }

    [AvaloniaFact]
    public void TheAppsCodePromptGivesTheSameTextsAsTheSnapshots()
    {
        using var h = new DesktopHarness();
        var prompt = h.Get<IVideoCodePrompt>();
        var engine = new VideoPageTests.FakeEngine { Kind = EngineKind.ThreeJs, Guide = "Use the TM3 helpers.\n", LocalMode = EngineCodeMode.Templates };
        foreach (var subtitles in new[] { true, false })
        {
            foreach (var local in new[] { true, false })
            {
                foreach (var style in new[] { null, Styled.Of(draw: DrawStyle.StickFigure) })
                {
                    prompt.System(engine, subtitles, style, ContentLanguages.English, local)
                        .ShouldBe(Styled.CodePrompt.System(engine, subtitles, style, ContentLanguages.English, local), $"subtitles {subtitles} local {local}");
                }
            }

            var input = Input();
            prompt.User(input, subtitles).ShouldBe(Styled.CodePrompt.User(input, subtitles));
        }

        prompt.User(Input(), "A frame line.").ShouldBe(Styled.CodePrompt.User(Input(), "A frame line."));
    }

    [AvaloniaFact]
    public void TheAppsPlanPromptGivesTheSameUserTextAsTheSnapshots()
    {
        using var h = new DesktopHarness();
        var prompt = h.Get<IPlanPrompt>();
        IReadOnlyList<PlanScene> scenes =
        [
            new(1, 4.25, "a map of the walls", ["The army marched."], "old walls at dawn"),
            new(2, 6, "ships on rollers", ["In 1453 the ships crossed the hill."], string.Empty),
        ];
        foreach (var style in new IVideoSettings?[] { null, Styled.Of(draw: DrawStyle.Auto, chosen: "warm ink"), Styled.Of(draw: DrawStyle.PixelArt) })
        {
            foreach (var part in new PlanPart?[] { null, new PlanPart(2, 3, 3, 3, 9) })
            {
                prompt.User("Siege", ContentLanguages.Turkish, style, scenes, part).ShouldBe(Styled.PlanPrompt.User("Siege", ContentLanguages.Turkish, style, scenes, part));
            }
        }
    }

    private static RenderInput Input()
    {
        var input = RenderInputBuilder.Build("Siege of Constantinople", ContentLanguages.English,
        [
            new("a map of the walls", "The army marched.", string.Empty, 6000),
            new("the gate", string.Empty, string.Empty, 3000),
        ], 1080, 1920, 30);
        input.Style = new RenderStyle { DrawStyle = "stick-figure" };
        return input;
    }
}
