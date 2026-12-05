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
    /// <summary>The music form's words (music 2), as DI makes them.</summary>
    public static TMConcept.Core.Music.IMusicPromptVocabulary MusicWords { get; } = new TMConcept.Core.Music.MusicPromptVocabulary();

    /// <summary>The piece the coding model may ask of a generated piece (music 4), as DI makes it.</summary>
    public static TMConcept.Core.Music.IMusicPieceFormat MusicPieces { get; } = new TMConcept.Core.Music.MusicPieceFormat(MusicWords);

    /// <summary>The music model's guide for the coding model (music 4), as DI makes it: the one field table and the length planner.</summary>
    public static TMConcept.Core.Music.IMusicModelGuide MusicGuides { get; } =
        new TMConcept.Core.Music.MusicModelGuide(MusicPieces, new TMConcept.Core.Music.MusicLengthPlanner());

    /// <summary>The JSON answer retry (0.1.77) without a failed answer folder.</summary>
    public static TMConcept.Core.Chat.IJsonAnswerRetry JsonRetry { get; } = new TMConcept.Core.Chat.JsonAnswerRetry(new DiscardedFailedAnswers());

    /// <summary>The narration tempos (S6), as DI makes them.</summary>
    public static TMConcept.Core.Speech.ITempoCatalog Tempos { get; } =
        new TMConcept.Core.Speech.TempoCatalog([new TMConcept.Core.Speech.TightTempo(), new TMConcept.Core.Speech.NaturalTempo(), new TMConcept.Core.Speech.RelaxedTempo()]);

    /// <summary>The motion intensities (S6), as DI makes them.</summary>
    public static IMotionCatalog Motions { get; } = new MotionCatalog([new CalmMotion(), new NormalMotion(), new LivelyMotion()]);

    /// <summary>The picture shapes (0.1.71), as DI registers them.</summary>
    public static TMConcept.Core.Frames.IFrameShapeCatalog Frames { get; } =
        new TMConcept.Core.Frames.FrameShapeCatalog([new TMConcept.Core.Frames.PortraitFrame(), new TMConcept.Core.Frames.LandscapeFrame()]);

    /// <summary>A job's direction and target length (0.1.90: the concept's), as DI registers it; after <see cref="Frames"/>, which it reads.</summary>
    public static IJobShape JobShape { get; } = new ConceptJobShape(Frames);

    /// <summary>Which direction a concept and a made video belong to (plan 0.1.92), as DI registers it; after <see cref="JobShape"/>.</summary>
    public static TMConcept.Core.Profiles.IShapeMembership Members { get; } = new TMConcept.Core.Profiles.ShapeMembership(JobShape, Frames);

    /// <summary>The video lengths (release 4), as DI registers them.</summary>
    public static TMConcept.Core.Lengths.IVideoLengthCatalog Lengths { get; } =
        new TMConcept.Core.Lengths.VideoLengthCatalog([new TMConcept.Core.Lengths.ShortVideo(), new TMConcept.Core.Lengths.LongVideo()]);

    /// <summary>The drawer's scene transitions (S7), as DI makes them (in any order: the catalog sorts them).</summary>
    public static TMConcept.Core.Scenes.ITransitionCatalog Transitions { get; } = new TMConcept.Core.Scenes.TransitionCatalog(
    [
        new TMConcept.Core.Scenes.CutTransition(), new TMConcept.Core.Scenes.CrossfadeTransition(), new TMConcept.Core.Scenes.BlurDissolveTransition(),
        new TMConcept.Core.Scenes.SlideTransition(), new TMConcept.Core.Scenes.WipeTransition(), new TMConcept.Core.Scenes.PushTransition(),
        new TMConcept.Core.Scenes.ZoomThroughTransition(), new TMConcept.Core.Scenes.DissolveTransition(), new TMConcept.Core.Scenes.IrisTransition(),
        new TMConcept.Core.Scenes.BlocksTransition(),
    ]);

    /// <summary>The drawing styles (S7).</summary>
    public static IDrawStyleCatalog DrawStyleCatalog { get; } = new DrawStyleCatalog();

    /// <summary>The look in effect (S7).</summary>
    public static ILookResolver Looks { get; } = new LookResolver(DrawStyleCatalog);

    /// <summary>The fonts installed on this computer (0.1.88: was a static class).</summary>
    public static ISystemFonts SystemFonts { get; } = new SystemFonts(new FontFileReader());

    /// <summary>The font and emphasis choices of a template (0.1.88: out of the static VideoStyleRules).</summary>
    public static IStyleTypography Typography { get; } = new StyleTypography(SystemFonts);

    /// <summary>The font files the app ships (0.1.88: was a static class).</summary>
    public static IVideoFontFiles FontFiles { get; } = new VideoFontFiles();

    /// <summary>The word highlight of the subtitles (0.1.88: was a static class).</summary>
    public static IWordHighlight Highlight { get; } = new WordHighlight(DrawStyleCatalog);

    /// <summary>The engines' dialects (S7).</summary>
    public static TMConcept.Core.Engines.IEngineDialect HyperFrames { get; } = new TMConcept.Core.Engines.HyperFramesDialect();

    /// <summary>Remotion's dialect (S7).</summary>
    public static TMConcept.Core.Engines.IEngineDialect Remotion { get; } = new TMConcept.Core.Engines.RemotionDialect();

    /// <summary>Revideo's dialect (S7).</summary>
    public static TMConcept.Core.Engines.IEngineDialect Revideo { get; } = new TMConcept.Core.Engines.RevideoDialect();

    /// <summary>Three.js's dialect (1 Dec 2026).</summary>
    public static TMConcept.Core.Engines.IEngineDialect ThreeJs { get; } = new TMConcept.Core.Engines.ThreeJsDialect();

    /// <summary>The dialect of an engine kind.</summary>
    public static TMConcept.Core.Engines.IEngineDialect Dialect(TMConcept.Core.Engines.EngineKind kind) =>
        new[] { HyperFrames, Remotion, Revideo, ThreeJs }.First(d => d.Kind == kind);

    /// <summary>What a reference video means for a template and a plan.</summary>
    public static TMConcept.Core.References.IReferenceTempoMapper References { get; } = new TMConcept.Core.References.ReferenceTempoMapper(Tempos);

    /// <summary>The scene format of a concept's script (S6).</summary>
    public static TMConcept.Core.Scenes.ISceneFormat SceneFormat { get; } = new TMConcept.Core.Scenes.SceneFormat(Lengths);

    /// <summary>The plan rules in the app's order (S6: from DI).</summary>
    public static IReadOnlyList<TMConcept.Core.Plans.IPlanRule> PlanRules { get; } =
    [
        new TMConcept.Core.Plans.TempoTargetRule(), new TMConcept.Core.Plans.BackgroundShareRule(), new TMConcept.Core.Plans.RepeatedShotRule(),
        new TMConcept.Core.Plans.BeatsPerSentenceRule(), new TMConcept.Core.Plans.LabelWordsRule(), new TMConcept.Core.Plans.SubtitleAreaRule(),
        new TMConcept.Core.Plans.ActionPointsRule(),
    ];

    /// <summary>The plan reader with every rule.</summary>
    public static TMConcept.Core.Plans.IPlanReader PlanReader { get; } = new TMConcept.Core.Plans.PlanReader(PlanRules, MusicPieces);

    /// <summary>The content kinds (0.1.72), as DI registers them (in any order: the catalog sorts them).</summary>
    public static TMConcept.Core.ContentKinds.IContentKindCatalog ContentKinds { get; } = new TMConcept.Core.ContentKinds.ContentKindCatalog(
    [
        new TMConcept.Core.ContentKinds.HistoryContentKind(), new TMConcept.Core.ContentKinds.InferredContentKind(),
        new TMConcept.Core.ContentKinds.ScienceContentKind(), new TMConcept.Core.ContentKinds.TechnologyContentKind(),
        new TMConcept.Core.ContentKinds.NatureContentKind(), new TMConcept.Core.ContentKinds.BiographyContentKind(),
        new TMConcept.Core.ContentKinds.MysteryContentKind(), new TMConcept.Core.ContentKinds.ListContentKind(),
        new TMConcept.Core.ContentKinds.CommentaryContentKind(),
    ]);

    /// <summary>The prompt modes by model family (0.1.72), as DI registers them.</summary>
    public static TMConcept.Core.PromptStyles.IPromptStyleSelector PromptStyles { get; } = new TMConcept.Core.PromptStyles.PromptStyleSelector(
        [new TMConcept.Core.PromptStyles.SmallFamilyRule(), new TMConcept.Core.PromptStyles.ParameterSizeRule()],
        new TMConcept.Core.PromptStyles.FullPromptStyle(), new TMConcept.Core.PromptStyles.SmallModelPromptStyle());

    /// <summary>
    /// The guide-less prompt (<see cref="TMConcept.Core.PromptStyles.PromptGuide.None"/>: no kind lines, full prompts) with
    /// <paramref name="profile"/>'s own job shape (its direction, length and seconds; review of 0.1.90: a prompt's seconds come from its guide).
    /// </summary>
    public static TMConcept.Core.PromptStyles.PromptGuide ShapeGuide(TMConcept.Core.Profiles.Profile profile)
    {
        var job = new TMConcept.Core.Videos.JobShapeSource(profile, null);
        var seconds = JobShape.SecondsOf(job);
        return TMConcept.Core.PromptStyles.PromptGuide.None with { Length = Lengths.Of(seconds), Frame = Frames.Of(JobShape.FormatOf(job)), Seconds = seconds };
    }

    /// <summary>The one provider every prompt asks (0.1.72).</summary>
    public static TMConcept.Core.PromptStyles.IPromptGuidance Guidance { get; } = new TMConcept.Core.PromptStyles.PromptGuidance(ContentKinds, PromptStyles, Lengths, Frames, JobShape);

    /// <summary>The parts of the plan prompt's user text, as the app registers them (code layout 2).</summary>
    public static IReadOnlyList<TMConcept.Core.Plans.IPlanUserSection> PlanUserSections { get; } =
    [
        new TMConcept.Core.Plans.PlanUserVideoSection(), new TMConcept.Core.Plans.PlanUserPartSection(), new TMConcept.Core.Plans.PlanUserLookSection(),
        new TMConcept.Core.Plans.PlanUserReferenceSection(References), new TMConcept.Core.Plans.PlanUserPitfallsSection(),
        new TMConcept.Core.Plans.PlanUserScenesSection(), new TMConcept.Core.Plans.PlanUserEndSection(),
    ];

    /// <summary>The parts of the plan prompt's system text, as the app registers them (S6; in any order: the prompt sorts them).</summary>
    public static IReadOnlyList<TMConcept.Core.Plans.IPlanPromptSection> PlanSections { get; } =
    [
        new TMConcept.Core.Plans.PlanFormatSection(), new TMConcept.Core.Plans.PlanBasicsSection(), new TMConcept.Core.Plans.PlanMotionSection(),
        new TMConcept.Core.Plans.PlanPaceSection(Transitions), new TMConcept.Core.Plans.PlanMusicSection(), new TMConcept.Core.Plans.PlanFrameSection(),
        new TMConcept.Core.Plans.PlanKindSection(), new TMConcept.Core.Plans.PlanLengthSection(), new TMConcept.Core.Plans.PlanMusicGuideSection(),
    ];

    /// <summary>The plan prompt with its parts (S6: from DI, in any order: the prompt sorts them).</summary>
    public static TMConcept.Core.Plans.IPlanPrompt PlanPrompt { get; } = new TMConcept.Core.Plans.PlanPrompt(
        PlanSections, Tempos, Motions, References, Looks, Frames, Guidance, Lengths, PlanUserSections, MusicPieces);

    /// <summary>The plan's system text for a motion and tempo, as the plan call and the estimate make it.</summary>
    public static string PlanSystem(MotionIntensity motion, TMConcept.Core.Speech.NarrationTempo tempo = TMConcept.Core.Speech.ITempoCatalog.DefaultTempo,
        string styleFamily = "", bool music = false) =>
        PlanSystem(motion, tempo, string.IsNullOrEmpty(styleFamily) ? [] : [styleFamily], music);

    /// <summary>The same for a style with several transition families and a reference video's targets.</summary>
    public static string PlanSystem(MotionIntensity motion, TMConcept.Core.Speech.NarrationTempo tempo, IReadOnlyList<string> styleFamilies, bool music = false,
        TMConcept.Core.Speech.TempoTarget? target = null) =>
        PlanPrompt.System(new TMConcept.Core.Plans.PlanPromptContext(Motions.Of(motion), Tempos.Of(tempo), styleFamilies, null, null, music, target));

    /// <summary>What the plan rules check, with a tempo and a motion (natural and normal when not given).</summary>
    public static TMConcept.Core.Plans.PlanCheck Check(IReadOnlyList<TMConcept.Core.Plans.PlanScene> scenes, IReadOnlyList<bool> pictures, bool subtitles,
        TMConcept.Core.Speech.NarrationTempo tempo = TMConcept.Core.Speech.ITempoCatalog.DefaultTempo, MotionIntensity motion = MotionIntensity.Normal,
        TMConcept.Core.Speech.TempoTarget? target = null) =>
        new(scenes, pictures, subtitles, Tempos.Of(tempo), Motions.Of(motion), target);

    /// <summary>The resolver every video uses.</summary>
    public static IStyleResolver Resolver { get; } = new StyleResolver(Tempos, Typography);

    /// <summary>The context of the image prompts (0.1.72).</summary>
    public static TMConcept.Core.Images.IImagePromptContext ImageContext { get; } = new TMConcept.Core.Images.ImagePromptContext(Guidance, Resolver);

    /// <summary>The render tokens of a video's settings.</summary>
    public static IRenderStyleBuilder Render { get; } =
        new RenderStyleBuilder(Resolver, Motions, [new PixelLayerContributor(DrawStyleCatalog), new FinishLayerContributor(Looks)], FontFiles, Typography,
            DrawStyleCatalog);

    /// <summary>The overlay the app draws.</summary>
    public static IStyleOverlay Overlay { get; } = new StyleOverlay(Resolver, Typography, Highlight);

    /// <summary>The template check of a video code.</summary>
    public static IVideoStyleCheck StyleCheck { get; } = new VideoStyleCheck(Resolver);

    /// <summary>The template block of the code prompt.</summary>
    public static IVideoStylePrompt StylePrompt { get; } = new VideoStylePrompt(Render, Motions, Looks, DrawStyleCatalog);

    /// <summary>The parts of the code model's system text, as the app registers them.</summary>
    public static IReadOnlyList<IVideoCodePromptSection> CodeSections { get; } =
    [
        new CodeGuideSection(), new CodeRoleSection(), new CodeContractSection(), new CodeLookSection(), new CodeDesignSection(), new CodeCaptionSection(),
        new CodeTransitionSection(), new CodeSafetySection(), new CodeSvgSection(), new CodeTemplateSection(), new CodeAnswerSection(),
        new CodeChecklistSection(),
    ];

    /// <summary>The parts of the code model's user text, as the app registers them.</summary>
    public static IReadOnlyList<IVideoCodeUserSection> CodeUserSections { get; } =
    [
        new CodeUserVideoSection(), new CodeUserFrameSection(), new CodeUserLanguageSection(), new CodeUserLookSection(DrawStyleCatalog), new CodeUserScenesSection(),
        new CodeUserEndSection(),
    ];

    /// <summary>The code model's system text.</summary>
    public static IVideoCodePrompt CodePrompt { get; } = new VideoCodePrompt(StylePrompt, Frames, CodeSections, CodeUserSections);

    /// <summary>The repair requests of the code call.</summary>
    public static IVideoCodeRepair CodeRepair { get; } = new VideoCodeRepair();

    /// <summary>What a made video was made with, read as the app reads it (<see cref="IVideoSettingsProvider.ForVersion"/>).</summary>
    public static VideoOptions OptionsOf(VideoRecord record) =>
        new VideoSettingsProvider([], NullLogger<VideoSettingsProvider>.Instance).ForVersion(record);

    /// <summary>The template checks, in the app's order.</summary>
    public static IChoiceProblems<VideoStyle> TemplateChecks { get; } =
        new ChoiceProblems<VideoStyle>([new TemplateNameCheck(), new TemplatePaletteCheck(), new TemplateFontCheck(Typography), new TemplateValuesCheck()]);

    /// <summary>The music sources (S2) with no music model and no library.</summary>
    public static TMConcept.Core.Music.IMusicSourceCatalog MusicSources { get; } = MusicSourcesFor.Of();

    /// <summary>
    /// The estimate of making videos with the app's cost lines (S5); <paramref name="music"/> null = no music line (its music is not counted).
    /// </summary>
    public static VideoCostEstimator Estimator(TMConcept.Core.Music.IMusicSourceCatalog? music = null)
    {
        var costs = new TMConcept.Core.Costs.CostCalculator();
        var code = new VideoCodeCost(costs, CodePrompt);
        var plans = new PlanPartsCost(costs, PlanPrompt, Lengths, new TMConcept.Core.Plans.PlanDrawer(), JobShape);
        List<IVideoCostLine> lines = [new CodeCallCostLine(code, plans), new PlanPartsCostLine(plans), new PlanNotesCostLine(code, plans, new TMConcept.Core.Plans.PlanDrawer()),
            new ImagePromptsCostLine(costs, Frames, ImageContext, new TMConcept.Core.Images.ImagePromptBuilder(DrawStyleCatalog, MusicPieces), new TMConcept.Core.Videos.QualityRules(), JobShape), new SceneImagesCostLine(),
            new NarrationCostLine()];
        if (music is not null)
        {
            lines.Add(new MusicCostLine(music));
        }

        return new VideoCostEstimator(costs, Resolver, code, lines, SceneFormat, PlanPrompt, Tempos, Motions, Frames, new TMConcept.Core.Plans.PlanDrawer(), new TMConcept.Core.Videos.QualityRules(), JobShape);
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
