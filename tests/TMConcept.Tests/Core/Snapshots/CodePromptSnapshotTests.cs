using System.Text;
using Shouldly;
using TMConcept.Core.Engines;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Tests.Desktop;

namespace TMConcept.Tests.Core.Snapshots;

/// <summary>
/// Code layout 2: the video code prompt became parts from DI (<see cref="IVideoCodePromptSection"/>, <see cref="IVideoCodeUserSection"/>,
/// <see cref="IVideoCodeRepair"/>). Its texts must stay the same byte for byte (prompt version 15 is kept on every video): every case is
/// compared with the class as it was.
/// </summary>
public sealed class CodePromptSnapshotTests
{
    private static readonly VideoCodePromptBefore Before = new(Styled.StylePrompt, Styled.Frames);

    public static TheoryData<EngineKind> Kinds => [EngineKind.HyperFrames, EngineKind.Remotion, EngineKind.Revideo];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void TheSystemTextIsTheSameAsBefore(EngineKind kind)
    {
        var engine = new VideoPageTests.FakeEngine { Kind = kind };
        foreach (var subtitles in new[] { true, false })
        {
            Styled.CodePrompt.System(engine, subtitles, null, ContentLanguages.English).ShouldBe(Before.System(engine, subtitles, null, ContentLanguages.English));
            foreach (var local in new[] { true, false })
            {
                foreach (var language in new[] { ContentLanguages.English, ContentLanguages.Turkish })
                {
                    foreach (var style in new[] { null, Style(subtitles, DrawStyle.StickFigure), Style(subtitles, DrawStyle.Auto) })
                    {
                        Styled.CodePrompt.System(engine, subtitles, style, language, local)
                            .ShouldBe(Before.System(engine, subtitles, style, language, local), $"{kind} subtitles {subtitles} local {local} {language} style {style is not null}");
                    }
                }
            }
        }
    }

    /// <summary>
    /// The engine's usage guide and the strict mode for a model on this computer (0.1.85 review): the guide part ends its text with one line
    /// break and the join adds the second, where the old code wrote both; a guide with trailing or only white space and the strict contract
    /// and checklist must still give the same bytes.
    /// </summary>
    [Fact]
    public void TheSystemTextWithAGuideAndTheStrictModeIsTheSameAsBefore()
    {
        foreach (var guide in new[] { "Use the TM3 helpers.\nKeep one timeline.  \n\n", "   \n", "One line." })
        {
            foreach (var mode in new[] { EngineCodeMode.Free, EngineCodeMode.Templates })
            {
                var engine = new VideoPageTests.FakeEngine { Kind = EngineKind.ThreeJs, Guide = guide, LocalMode = mode };
                foreach (var subtitles in new[] { true, false })
                {
                    Styled.CodePrompt.System(engine, subtitles, null, ContentLanguages.English).ShouldBe(Before.System(engine, subtitles, null, ContentLanguages.English));
                    foreach (var local in new[] { true, false })
                    {
                        foreach (var style in new[] { null, Style(subtitles, DrawStyle.Auto) })
                        {
                            Styled.CodePrompt.System(engine, subtitles, style, ContentLanguages.Turkish, local)
                                .ShouldBe(Before.System(engine, subtitles, style, ContentLanguages.Turkish, local), $"guide «{guide}» {mode} subtitles {subtitles} local {local} style {style is not null}");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void TheUserTextIsTheSameAsBefore()
    {
        foreach (var (width, height) in new[] { (1080, 1920), (1920, 1080) })
        {
            foreach (var style in new[] { string.Empty, "stick-figure", Styled.DrawStyleCatalog.Of(DrawStyle.Flat).Key })
            {
                foreach (var language in new[] { ContentLanguages.English, ContentLanguages.German })
                {
                    var input = Input(width, height, style, language);
                    foreach (var subtitles in new[] { true, false })
                    {
                        Styled.CodePrompt.User(input, subtitles).ShouldBe(Before.User(input, subtitles));
                        var engineInput = RenderInputBuilder.ForEngine(input, subtitles);
                        Styled.CodePrompt.User(engineInput, subtitles).ShouldBe(Before.User(engineInput, subtitles));
                    }

                    Styled.CodePrompt.User(input).ShouldBe(VideoCodePromptBefore.User(input));
                    Styled.CodePrompt.User(input, "A frame line.").ShouldBe(VideoCodePromptBefore.User(input, "A frame line."));
                }
            }
        }
    }

    [Fact]
    public void TheRepairRequestsAreTheSameAsBefore()
    {
        var engine = new VideoPageTests.FakeEngine();
        IReadOnlyList<string> findings =
        [
            "line 3: HTML injection (use textContent)", "Required structure missing: x", "Module syntax", "Import not allowed: y", "hidden text",
            "line 9: address", "another page or window", "progress bar", ImageUseCheck.FindingStart + " z", "something else",
        ];
        Styled.CodeRepair.Request(engine, "let a = 1;", findings).ShouldBe(VideoCodePromptBefore.Repair(engine, "let a = 1;", findings));
        Styled.CodeRepair.Request("let a = 1;", "line 1: address «x»").ShouldBe(VideoCodePromptBefore.Repair("let a = 1;", "line 1: address «x»"));
        foreach (var finding in findings)
        {
            Styled.CodeRepair.Fix(finding).ShouldBe(VideoCodePromptBefore.Fix(finding));
        }
    }

    [Fact]
    public void ThePartsStandInTheirOrderOnce()
    {
        Styled.CodeSections.Select(s => s.Order).ShouldBeUnique();
        Styled.CodeUserSections.Select(s => s.Order).ShouldBeUnique();
        new StringBuilder().Append(Styled.CodePrompt.System(new VideoPageTests.FakeEngine(), true, null, ContentLanguages.English))
            .ToString().ShouldStartWith("You are a motion designer");
    }

    private static VideoSettings Style(bool subtitles, DrawStyle drawStyle) => Styled.Of(new VideoStyle
    {
        Name = "t",
        Identity = { Subtitles = subtitles, ProgressBar = true, FontId = "anton", TitleStyle = TitleStyle.Band, TitlePosition = TitlePosition.MiddleLeft, Closing = ClosingPlacement.Both },
    }, drawStyle, MotionIntensity.Calm);

    private static RenderInput Input(int width, int height, string style, string language)
    {
        var input = RenderInputBuilder.Build("Siege «of» Constantinople", language,
        [
            new("a map of the walls", "The army marched.", string.Empty, 6000),
            new("ships on rollers", "In 1453 the ships crossed the hill.", "images/2.png", 4200),
            new("the gate", string.Empty, string.Empty, 3000),
        ], width, height, 30);
        input.Style = new RenderStyle { DrawStyle = style };
        input.Scenes[1].Transition = "fade";
        input.Scenes[2].Transition = "cut";
        return input;
    }
}
