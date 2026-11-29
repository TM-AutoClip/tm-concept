using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Core.Render;
using TMConcept.Core.Videos;
using TMConcept.Core.Styles;

namespace TMConcept.Tests;

/// <summary>
/// The style services and frozen video settings of the tests (S1, 28 Nov 2026): the real resolver and checks, and settings made like the
/// provider makes them, so a test reads like the code it tests. The look defaults to the template defaults before S1 (no style chosen,
/// normal motion, finishing off) so a test that sets nothing tests what it did before.
/// </summary>
internal static class Styled
{
    /// <summary>The resolver every video uses.</summary>
    public static IStyleResolver Resolver { get; } = new StyleResolver();

    /// <summary>The render tokens of a video's settings.</summary>
    public static IRenderStyleBuilder Render { get; } = new RenderStyleBuilder(Resolver);

    /// <summary>The overlay the app draws.</summary>
    public static IStyleOverlay Overlay { get; } = new StyleOverlay(Resolver);

    /// <summary>The template check of a video code.</summary>
    public static IVideoStyleCheck StyleCheck { get; } = new VideoStyleCheck(Resolver);

    /// <summary>The template block of the code prompt.</summary>
    public static IVideoStylePrompt StylePrompt { get; } = new VideoStylePrompt(Render);

    /// <summary>The code model's system text.</summary>
    public static IVideoCodePrompt CodePrompt { get; } = new VideoCodePrompt(StylePrompt);

    /// <summary>What a made video was made with, read as the app reads it (<see cref="IVideoSettingsProvider.ForVersion"/>).</summary>
    public static VideoOptions OptionsOf(VideoRecord record) =>
        new VideoSettingsProvider([], NullLogger<VideoSettingsProvider>.Instance).ForVersion(record);

    /// <summary>The template checks, in the app's order.</summary>
    public static IChoiceProblems<VideoStyle> TemplateChecks { get; } =
        new ChoiceProblems<VideoStyle>([new TemplateNameCheck(), new TemplatePaletteCheck(), new TemplateFontCheck(), new TemplateValuesCheck()]);

    /// <summary>The music sources (S2) with no music model and no library.</summary>
    public static TMConcept.Core.Music.IMusicSourceCatalog MusicSources { get; } = MusicSourcesFor.Of();

    /// <summary>
    /// The estimate of making videos with the app's cost lines (S5); <paramref name="music"/> null = no music line (its music is not counted).
    /// </summary>
    public static VideoCostEstimator Estimator(TMConcept.Core.Music.IMusicSourceCatalog? music = null)
    {
        var costs = new TMConcept.Core.Costs.CostCalculator();
        var code = new VideoCodeCost(costs, CodePrompt);
        List<IVideoCostLine> lines = [new CodeCallCostLine(code), new PlanNotesCostLine(code), new ImagePromptsCostLine(costs), new SceneImagesCostLine(),
            new NarrationCostLine()];
        if (music is not null)
        {
            lines.Add(new MusicCostLine(music));
        }

        return new VideoCostEstimator(costs, Resolver, code, lines);
    }

    /// <summary>The music checks.</summary>
    public static IChoiceProblems<VideoMedia> MediaChecks { get; } = new ChoiceProblems<VideoMedia>([new MusicChoiceCheck(MusicSources)]);

    /// <summary>A video's frozen settings of <paramref name="template"/> with a look, music and reference, and the model's own style choice.</summary>
    public static VideoSettings Of(VideoStyle? template = null, DrawStyle draw = DrawStyle.Auto, MotionIntensity motion = MotionIntensity.Normal,
        bool finish = false, VideoMusic? music = null, TMConcept.Core.References.ReferenceTempoProfile? reference = null, string chosen = "")
    {
        var builder = new VideoSettingsBuilder
        {
            Look = new VideoLook { DrawStyle = draw, Motion = motion, Finish = finish },
            Media = new VideoMedia { Music = music ?? new VideoMusic(), Reference = reference },
        };
        builder.UseTemplate(template ?? new VideoStyle(), VideoSettingsProblem.NoTemplate);
        var settings = builder.Build().Settings!;
        return chosen.Length > 0 ? settings.WithRun(new RunLook { Words = chosen }) : settings;
    }
}
