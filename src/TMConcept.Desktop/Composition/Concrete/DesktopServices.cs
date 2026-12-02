using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Keys;
using TMConcept.Core.Localization;
using TMConcept.Core.Models;
using TMConcept.Core.Notifications;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Templates;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Notifications;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;
using TMConcept.Storage.Stores;

namespace TMConcept.Desktop.Composition;

/// <summary>The composition root: every service of the app. Lists (pages, settings sections, providers, engines) come from here.</summary>
public static class DesktopServices
{
    /// <summary>Every operating system module; the tests validate the container with each (0.1.78), not only the test machine's.</summary>
    internal static IReadOnlyList<IOsModule> AllOs { get; } = [new WindowsOsModule(), new LinuxOsModule()];

    /// <summary>The operating system module of this computer.</summary>
    public static IOsModule CurrentOs { get; } =
        AllOs.FirstOrDefault(m => m.IsCurrent) ?? throw new PlatformNotSupportedException("TM Concept runs on Windows and Linux.");

    /// <summary>Builds the service provider with this computer's services (<see cref="CurrentOs"/>).</summary>
    public static ServiceProvider Build(AppPaths paths, Action<IServiceCollection>? overrides = null) => Build(paths, CurrentOs, overrides);

    /// <summary>Builds the service provider with <paramref name="os"/>'s services (the tests validate every system's, 0.1.78).</summary>
    internal static ServiceProvider Build(AppPaths paths, IOsModule os, Action<IServiceCollection>? overrides)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var services = new ServiceCollection();
        // Created (and disposed: the file is closed) by the container: Information and above, one file per day, kept 7 days.
        // Paths are masked with this app's folders: the library (profile and video folder names), a data or documents folder outside home.
        services.AddSingleton(LogScrubber.For(paths));
        services.AddSingleton<ILoggerProvider>(s => new FileLoggerProvider(paths.LogDirectory, LogRules.AppKind, s.GetRequiredService<TimeProvider>(),
            s.GetRequiredService<LogScrubber>()));
        services.AddLogging(b => b.SetMinimumLevel(FileLoggerProvider.MinimumLevel));

        // Package C (user-facing errors): warnings and errors of every logger also reach the activity panel. The feed is taken on the first
        // line, not here: the activity log needs a logger, so resolving it while the logger factory is built would be a cycle.
        services.AddSingleton<ILoggerProvider>(s => new ActivityLoggerProvider(() => s.GetService<IActivityFeed>(), s.GetRequiredService<LogScrubber>()));
        services.AddSingleton(TimeProvider.System);
        // The app's step timer: the start steps before the services are measured on the same one (Program).
        services.AddSingleton<Core.Diagnostics.IStepTimer>(Core.Diagnostics.StepTimer.Process);
        // 0.1.77: the log folder's retention (7 days, 12 MB all together; the report reads it too), the unreadable model answers kept masked
        // (G8) and the one JSON answer retry that keeps them.
        services.AddSingleton<ILogRetention>(new LogRetention());
        services.AddSingleton<Core.Diagnostics.IFailedAnswerLog, Diagnostics.FileFailedAnswerLog>();
        services.AddSingleton<Core.Chat.IJsonAnswerRetry, Core.Chat.JsonAnswerRetry>();
        services.AddSingleton(s => new CrashLog(s.GetRequiredService<ILoggerFactory>().CreateLogger("TMConcept.Crash")));
        services.AddSingleton(paths);
        services.AddSingleton<IAppPaths>(paths);
        services.AddSingleton<UiPreferencesFile>();
        services.AddSingleton<Localizer>();
        services.AddSingleton<ILocalizer>(s => s.GetRequiredService<Localizer>());
        services.AddSingleton<LanguageResources>();
        services.AddSingleton(os);
        services.AddSingleton<ITemplateSource, EmbeddedTemplateSource>();

        AddStorage(services, os);
        ProviderServices.Add(services);
        services.AddSingleton<Core.Processes.IProcessRunner, Engines.Processes.ProcessRunner>();
        services.AddSingleton(Engines.Tools.DownloadTransport.Network);
        services.AddSingleton<Engines.Tools.ToolDownloader>();
        services.AddSingleton<Core.Tools.IArchiveDownloader>(s => s.GetRequiredService<Engines.Tools.ToolDownloader>());
        services.AddSingleton<Core.Tools.IZipEntryDownloader, Engines.Tools.ZipEntryDownloader>();
        // S4 (code layout report, B12 + B13): one ffmpeg runner for every ffmpeg class, the mux's command made of parts (a new layer = a new part).
        services.AddSingleton<Engines.Media.IFfmpeg, Engines.Media.FfmpegRunner>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.NarrationMixPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.SubtitleBurnPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.PhotoOverlayPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.FadeTransitionPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.MusicBedPart>();
        services.AddSingleton<Engines.Media.IMuxCommand, Engines.Media.FfmpegMuxCommand>();
        services.AddSingleton<Core.Media.IMediaTools, Engines.Media.FfmpegMedia>();
        services.AddSingleton<Core.Media.IMotionFrames, Engines.Media.FfmpegMotionFrames>();
        services.AddSingleton<Core.Media.IPlanSheet, Engines.Media.FfmpegPlanSheet>();
        // S6 (code layout report, B20 + B16): the scene format, the plan rules and the plan prompt's parts from DI, the tempos and motions as
        // one class each (a new rule, prompt part, tempo or motion is a new registration here).
        services.AddSingleton<Core.Scenes.ISceneFormat, Core.Scenes.SceneFormat>();
        services.AddSingleton<Concepts.ISceneWarnings, Concepts.SceneWarnings>();
        services.AddSingleton<Core.Speech.ITempoProfile, Core.Speech.TightTempo>();
        services.AddSingleton<Core.Speech.ITempoProfile, Core.Speech.NaturalTempo>();
        services.AddSingleton<Core.Speech.ITempoProfile, Core.Speech.RelaxedTempo>();
        services.AddSingleton<Core.Speech.ITempoCatalog, Core.Speech.TempoCatalog>();

        // 0.1.71: the picture shapes (tall, wide); a new shape is a new class here.
        services.AddSingleton<Core.Frames.IFrameShape, Core.Frames.PortraitFrame>();
        services.AddSingleton<Core.Frames.IFrameShape, Core.Frames.LandscapeFrame>();
        services.AddSingleton<Core.Frames.IFrameShapeCatalog, Core.Frames.FrameShapeCatalog>();

        // Release 4: the video lengths (a short video as before, a long horizontal one in chapters); a new length is a new class here.
        services.AddSingleton<Core.Lengths.IVideoLength, Core.Lengths.ShortVideo>();
        services.AddSingleton<Core.Lengths.IVideoLength, Core.Lengths.LongVideo>();
        services.AddSingleton<Core.Lengths.IVideoLengthCatalog, Core.Lengths.VideoLengthCatalog>();

        // 0.1.72 (report "concept-konu-istem-yatay" §4): the content kinds (a new kind is a new class and its fragment files here), the prompt
        // modes chosen by model family (a new family is a new rule here) and the one provider every prompt asks.
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.InferredContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.HistoryContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.ScienceContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.TechnologyContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.NatureContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.BiographyContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.MysteryContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.ListContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKind, Core.ContentKinds.CommentaryContentKind>();
        services.AddSingleton<Core.ContentKinds.IContentKindCatalog, Core.ContentKinds.ContentKindCatalog>();
        services.AddSingleton<Core.PromptStyles.FullPromptStyle>();
        services.AddSingleton<Core.PromptStyles.SmallModelPromptStyle>();
        services.AddSingleton<Core.PromptStyles.IPromptStyleRule, Core.PromptStyles.ParameterSizeRule>();
        services.AddSingleton<Core.PromptStyles.IPromptStyleRule, Core.PromptStyles.SmallFamilyRule>();
        services.AddSingleton<Core.PromptStyles.IPromptStyleSelector, Core.PromptStyles.PromptStyleSelector>();
        services.AddSingleton<Core.PromptStyles.IPromptGuidance, Core.PromptStyles.PromptGuidance>();

        // Release 3 (report "concept-konu-istem-yatay" §2-§3): the concept types (a new type is a new class and its prompt files here) and the
        // weighted interest: every signal is a class here, the weights and the exploration share live in the one settings provider.
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.StoryConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.ListConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.MysteryConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.DocumentaryConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.ComparisonConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.MythFactConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.WhatIfConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.DayInLifeConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptType, Core.ConceptTypes.ExplainerConceptType>();
        services.AddSingleton<Core.ConceptTypes.IConceptTypeCatalog, Core.ConceptTypes.ConceptTypeCatalog>();
        services.AddSingleton<Core.Interest.IInterestSettingsProvider, Core.Interest.InterestSettingsProvider>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.ConceptWrittenSignal>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.VideoProducedSignal>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.VideoLikedSignal>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.VideoDislikedSignal>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.TopicTrashedSignal>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.StyleLikedSignal>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.StyleDislikedSignal>();
        services.AddSingleton<Core.Interest.IInterestSignal, Core.Interest.TellingTrashedSignal>();
        services.AddSingleton<Core.Interest.IInterestProfiler, Core.Interest.InterestProfiler>();
        services.AddSingleton<Core.Images.IImagePromptContext, Core.Images.ImagePromptContext>();
        services.AddSingleton<Core.Speech.IVoiceTone, Core.Speech.ChannelVoiceTone>();
        services.AddSingleton<Core.Styles.IMotionProfile, Core.Styles.CalmMotion>();
        services.AddSingleton<Core.Styles.IMotionProfile, Core.Styles.NormalMotion>();
        services.AddSingleton<Core.Styles.IMotionProfile, Core.Styles.LivelyMotion>();
        services.AddSingleton<Core.Styles.IMotionCatalog, Core.Styles.MotionCatalog>();
        services.AddSingleton<Core.References.IReferenceTempoMapper, Core.References.ReferenceTempoMapper>();

        // S7 (code layout report, B17 + B18): one class per scene transition (a new transition is a new registration here) and the drawing
        // styles with the look in effect resolved in one place.
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.CutTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.CrossfadeTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.BlurDissolveTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.SlideTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.WipeTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.PushTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.ZoomThroughTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.DissolveTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.IrisTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.BlocksTransition>();
        services.AddSingleton<Core.Scenes.ITransitionCatalog, Core.Scenes.TransitionCatalog>();
        services.AddSingleton<Core.Styles.IDrawStyleCatalog, Core.Styles.DrawStyleCatalog>();
        services.AddSingleton<Core.Styles.ILookResolver, Core.Styles.LookResolver>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.BackgroundShareRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.RepeatedShotRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.BeatsPerSentenceRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.LabelWordsRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.SubtitleAreaRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.ActionPointsRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.TempoTargetRule>();
        services.AddSingleton<Core.Plans.IPlanReader, Core.Plans.PlanReader>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanBasicsSection>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanFrameSection>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanLengthSection>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanKindSection>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanMotionSection>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanPaceSection>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanMusicSection>();
        services.AddSingleton<Core.Plans.IPlanPromptSection, Core.Plans.PlanFormatSection>();
        services.AddSingleton<Core.Plans.IPlanPrompt, Core.Plans.PlanPrompt>();
        services.AddSingleton<Core.Plans.ScenePlanner>();

        // 0.1.45 (C4, F7, F8, S6): the ready music library (a component, downloaded after a confirmation), the music analysis with the app's
        // ffmpeg and the Openverse audio search (no key; only when the user searches).
        services.AddSingleton<Core.Music.MusicLibraryStore>();
        services.AddSingleton<Core.Music.IMusicLibrary>(s => s.GetRequiredService<Core.Music.MusicLibraryStore>());
        services.AddSingleton<Core.Music.IMusicFileUsage, Core.Music.MusicFileUsage>();
        services.AddSingleton<Core.Components.IComponentSource, Core.Music.MusicLibraryComponentSource>();
        services.AddSingleton<Core.Music.IMusicAudio, Engines.Media.FfmpegMusicAudio>();
        services.AddSingleton<Core.Music.IMusicSearch, Providers.Music.OpenverseAudioClient>();
        // 0.1.46 (C5): generated music — the local ACE-Step 1.5 through rakkase (two components, installed only after a yes) and the online
        // Lyria / ElevenLabs Music models.
        services.AddSingleton<Speech.Music.RakkaseLayout>();
        services.AddSingleton<Speech.Music.RakkaseInstaller>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Music.MusicComponentSource>();
        services.AddSingleton<ILocalModelSource, Speech.Music.MusicModelSource>();
        services.AddSingleton<Core.Music.IAudioGenerator, Speech.Music.RakkaseMusicGenerator>();
        // 28 Nov 2026: the MusicGen, MAGNeT, AudioLDM 2, DiffRhythm, SongGeneration and YuE families (most with non-commercial weights: the orange warning and a one-time question;
        // each family its own Python environment, each model its own weights component, all installed only after a yes).
        services.AddSingleton<Speech.Music.LocalMusicLayout>();
        // 0.1.61: the scripts' progress lines ("TMC-P: 2/3 16/40 blocks"), read the same way for every family.
        services.AddSingleton<Core.Music.IMusicProgressParser, Speech.Music.MusicProgressLineParser>();
        services.AddSingleton<Speech.Music.LocalMusicStore>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Music.LocalMusicComponentSource>();
        // S8 (29 Nov 2026): these registrations are the list of families; the components are made from them (ILocalMusicFamilyGenerator).
        AddLocalMusicFamily<Speech.Music.MusicGenGenerator>(services);
        AddLocalMusicFamily<Speech.Music.MagnetGenerator>(services);
        AddLocalMusicFamily<Speech.Music.AudioLdm2Generator>(services);
        // DiffRhythm 1.2 and 1.0 (instrumental), SongGeneration, YuE2 and YuE 1 (these sing the user's words; YuE 1 is Apache-2.0).
        AddLocalMusicFamily<Speech.Music.DiffRhythmGenerator>(services);
        AddLocalMusicFamily<Speech.Music.DiffRhythmLegacyGenerator>(services);
        AddLocalMusicFamily<Speech.Music.SongGenerationGenerator>(services);
        AddLocalMusicFamily<Speech.Music.Yue2Generator>(services);
        AddLocalMusicFamily<Speech.Music.YueGenerator>(services);

        // "Program composes" (0.1.55): the app's own composer, played by spessasynth_core with the MuseScore General SoundFont on the processor.
        services.AddSingleton<Engines.Music.ISoundFontStore, Engines.Music.SoundFontStore>();
        services.AddSingleton<Engines.Music.SpessaSynthRenderer>();
        services.AddSingleton<Core.Music.IMidiRenderer>(s => s.GetRequiredService<Engines.Music.SpessaSynthRenderer>());
        services.AddSingleton<Core.Components.IComponentSource, Engines.Music.MusicSynthComponentSource>();
        services.AddSingleton<Core.Music.IScoreWriter, Core.Music.ProgramScoreWriter>();
        services.AddSingleton<Core.Music.IAudioGenerator, Core.Music.ScoreMusicGenerator>();
        services.AddSingleton<Core.Music.IAudioGenerator, Providers.Music.LyriaMusicGenerator>();
        services.AddSingleton<Core.Music.IAudioGenerator, Providers.Music.ElevenLabsMusicGenerator>();
        services.AddSingleton<Core.Music.IMusicGenerators, Core.Music.MusicGenerators>();
        // 0.1.54: "Müziklerim" (made on the Müzik üret page or added there) and the page's maker.
        services.AddSingleton<Core.Music.MyMusicStore>();
        services.AddSingleton<Core.Music.IMyMusic>(s => s.GetRequiredService<Core.Music.MyMusicStore>());
        services.AddSingleton<Core.Music.IMusicPieceRunner, Core.Music.MusicPieceRunner>();
        services.AddSingleton<Core.Music.IMusicProducer, Core.Music.MusicProducer>();
        services.AddSingleton<Core.Music.IMusicFileCopier, Core.Music.MusicFileCopier>();

        // S2 (28 Nov 2026): one handler per music source; the form, the checks, the estimate and the music step ask the catalog for the one of a source.
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.OffMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.MyMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.LibraryMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.LocalGeneratedMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.OnlineGeneratedMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.OwnFileMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceCatalog, Core.Music.MusicSourceCatalog>();
        services.AddSingleton<Core.Music.IMusicMaker, Core.Music.MusicMaker>();
        services.AddSingleton<Core.Videos.VideoMusicStep>();
        // 0.1.48 (F5, S3): the subtitles' word times heard by whisper.cpp (program and model are components, installed only after a yes);
        // without them the subtitles keep their estimated times.
        services.AddSingleton(s => new Engines.Recognition.RecognizerModelStore(s.GetRequiredService<Core.Paths.IAppPaths>(),
            s.GetRequiredService<Engines.Tools.ResumingDownloader>(), s.GetRequiredService<ILogger<Engines.Recognition.RecognizerModelStore>>()));
        services.AddSingleton<Core.Components.IComponentSource, Engines.Recognition.RecognizerComponentSource>();
        services.AddSingleton<Core.Subtitles.IWordRecognizer, Engines.Recognition.WhisperCppRecognizer>();
        services.AddSingleton<Core.Videos.SubtitleTimingStep>();
        // 0.1.52 (S1): the template's reference video — yt-dlp (a component installed only after a yes), ffmpeg's frames and sound, numbers only.
        services.AddSingleton<Core.Components.IComponentSource, Engines.References.YtDlpComponentSource>();
        services.AddSingleton<Core.References.IReferenceDownloader, Engines.References.YtDlpDownloader>();
        services.AddSingleton<Core.References.IReferenceVideoReader, Engines.Media.FfmpegReferenceVideo>();
        services.AddSingleton<Core.References.IReferenceMeasurer, Core.References.ReferenceMeasurer>();
        // S1 (28 Nov 2026): what a video's settings resolve to, what a template or a music choice may hold, and the one provider of a video's
        // settings (its sources are the video page's choice sections, AddVideoChoice).
        services.AddSingleton<Core.Styles.IStyleResolver, Core.Styles.StyleResolver>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplateNameCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplatePaletteCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplateFontCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplateValuesCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoMedia>, Core.Styles.MusicChoiceCheck>();
        services.AddSingleton<Core.Styles.IChoiceProblems<Core.Styles.VideoStyle>, Core.Styles.ChoiceProblems<Core.Styles.VideoStyle>>();
        services.AddSingleton<Core.Styles.IChoiceProblems<Core.Styles.VideoMedia>, Core.Styles.ChoiceProblems<Core.Styles.VideoMedia>>();
        services.AddSingleton<Core.Styles.IVideoSettingsProvider, Core.Styles.VideoSettingsProvider>();
        // The services that turn a video's settings into its tokens, prompt, code check and overlay (S1: no longer static methods taking the resolver).
        services.AddSingleton<Core.Render.IRenderStyleContributor, Core.Render.FinishLayerContributor>();
        services.AddSingleton<Core.Render.IRenderStyleContributor, Core.Render.PixelLayerContributor>();
        services.AddSingleton<Core.Render.IRenderStyleBuilder, Core.Render.RenderStyleBuilder>();
        services.AddSingleton<Core.Videos.IVideoStylePrompt, Core.Videos.VideoStylePrompt>();
        services.AddSingleton<Core.Videos.IVideoCodePrompt, Core.Videos.VideoCodePrompt>();
        services.AddSingleton<Core.Styles.IVideoStyleCheck, Core.Styles.VideoStyleCheck>();
        services.AddSingleton<Core.Styles.IStyleOverlay, Core.Styles.StyleOverlay>();
        services.AddSingleton<Core.Videos.VideoAssembler>();
        services.AddSingleton<Core.Videos.IQualityReviewer, Core.Videos.QualityReviewer>();
        services.AddSingleton<Core.Videos.QualityStep>();
        services.AddSingleton<Core.Videos.VideoPipeline>();

        // The first make's steps in the order of the work (S5 of the code layout report, B19): a new step is a new registration here.
        services.AddSingleton<Core.Videos.ISceneImageMaker, Core.Videos.SceneImageMaker>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.PrepareVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.SpeechVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.ImagesVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.TimingVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.PlanReviewVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.CodeRenderVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.QualityVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.SaveVideoStep>();
        // 0.1.28: deleting something deletes everything it generated, for good (files first, the record after).
        services.AddSingleton<Core.Deletion.VideoDeletion>();
        services.AddSingleton<Core.Deletion.ConceptDeletion>();
        services.AddSingleton<Core.Deletion.ProfileDeletion>();
        services.AddSingleton<Core.Videos.IVideoQueueRunner, Core.Videos.VideoQueueRunner>();
        services.AddSingleton<Core.Videos.SceneNarrator>();
        services.AddSingleton<Core.Videos.VideoRemaker>();
        services.AddSingleton<Core.Videos.IScenePlanUpdater, Core.Videos.ScenePlanUpdater>();
        services.AddSingleton<Core.Videos.SceneFixer>();
        services.AddSingleton<Core.Videos.IVideoCodeCost, Core.Videos.VideoCodeCost>();
        services.AddSingleton<Core.Videos.IPlanPartsCost, Core.Videos.PlanPartsCost>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.CodeCallCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.PlanPartsCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.PlanNotesCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.ImagePromptsCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.SceneImagesCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.NarrationCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.MusicCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostEstimator, Core.Videos.VideoCostEstimator>();
        services.AddSingleton<Speech.Speech.SpeechModelInstaller>();
        services.AddSingleton(s => new Speech.Speech.SpeechWorkerClient(s.GetRequiredService<Core.Processes.IChildProcessGuard>(),
            s.GetRequiredService<ILogger<Speech.Speech.SpeechWorkerClient>>()) { LogDirectory = paths.LogDirectory, LibraryDirectory = paths.LibraryDirectory });
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.SupertonicSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.KokoroSpeechEngine>();
        services.AddSingleton<Core.Speech.IVoiceSampleConverter, Engines.Media.FfmpegVoiceSampleConverter>();
        services.AddSingleton<Core.Speech.VoiceSampleLibrary>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.PocketSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.ChatterboxSpeechEngine>();

        // The Python voices (0.1.17): uv installs a pinned Python and one environment per voice family into <tools>/speech-py; each voice speaks
        // in one Python worker (one voice at a time), on an NVIDIA card through CUDA when there is one; uv's cache is emptied after each install run (2 Dec).
        services.AddSingleton<Speech.Python.PythonLayout>();
        services.AddSingleton<Speech.Python.PythonInstaller>();
        services.AddSingleton<Core.Components.IInstallCleanup, Speech.Python.UvCacheCleanup>();
        services.AddSingleton<Speech.Python.PythonModelStore>();
        services.AddSingleton<Speech.Python.PythonWorkerClient>();
        foreach (var voice in Speech.Python.PythonVoices.All)
        {
            services.AddSingleton<Core.Speech.ISpeechEngine>(s => new Speech.Python.PythonSpeechEngine(voice, s.GetRequiredService<Speech.Python.PythonLayout>(),
                s.GetRequiredService<Speech.Python.PythonInstaller>(), s.GetRequiredService<Speech.Python.PythonModelStore>(),
                s.GetRequiredService<Speech.Python.PythonWorkerClient>(), s.GetRequiredService<Core.Speech.VoiceSampleLibrary>(),
                s.GetRequiredService<Core.Hardware.IGpuInfo>(), s.GetRequiredService<ILogger<Speech.Python.PythonSpeechEngine>>()));
        }

        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.AhenkCepSpeechEngine>();
        services.AddSingleton<Speech.Embeddings.LocalEmbedder>();
        services.AddSingleton<Core.Duplicates.ILocalEmbedder>(s => s.GetRequiredService<Speech.Embeddings.LocalEmbedder>());
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.OpenAISpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.GeminiSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.GoogleCloudSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.ElevenLabsSpeechEngine>();
        // 0.1.47 (C6, H4): the voices of the user's ElevenLabs account, read when a key is saved and when a voice picker shows them.
        services.AddSingleton<Core.Speech.IAccountVoiceSource, Providers.Speech.ElevenLabsVoiceSource>();
        services.AddSingleton<Core.Speech.AccountVoiceLibrary>();
        services.AddSingleton<Core.Pronunciation.ISpeechTextNormalizer, Core.Pronunciation.TurkishSpeechTextNormalizer>();
        services.AddSingleton<Core.Pronunciation.PronunciationService>();
        services.AddSingleton<Core.Speech.SpeechService>();
        services.AddSingleton<Core.Images.IImageEngine, Providers.Images.FalImageEngine>();
        services.AddSingleton<Core.Images.IImageEngine, Providers.Images.OpenAIImageEngine>();
        services.AddSingleton<Core.Images.IImageEngine, Providers.Images.ZaiImageEngine>();
        // 0.1.17: image model weights (several GB each) come through the downloader that retries and resumes a broken transfer.
        services.AddSingleton<Engines.Tools.ResumingDownloader>();
        services.AddSingleton(s => new Engines.Images.LocalImageStore(s.GetRequiredService<Core.Paths.IAppPaths>(), s.GetRequiredService<Engines.Tools.ResumingDownloader>(),
            s.GetRequiredService<ILogger<Engines.Images.LocalImageStore>>()));
        services.AddSingleton<Core.Hardware.ISystemMemory, Engines.Hardware.SystemMemory>();
        services.AddSingleton<Core.Images.IImageEngine, Engines.Images.SdCppImageEngine>();
        // Package A (graphics cards, image builds): the card detector (its sources come from the OS module), the Image acceleration setting
        // of preferences.json and the image build choice the image engine and the stable-diffusion.cpp component share.
        services.AddSingleton<Engines.Hardware.IComputeRuntimeProbe, Engines.Hardware.NativeRuntimeProbe>();
        services.AddSingleton<Core.Hardware.IGpuInfo, Engines.Hardware.GpuDetector>();
        services.AddSingleton<PreferencesImageAcceleration>();
        services.AddSingleton<Core.Hardware.IImageAccelerationSetting>(s => s.GetRequiredService<PreferencesImageAcceleration>());
        services.AddSingleton<PreferencesOcrAcceleration>();
        services.AddSingleton<Core.Hardware.IOcrAccelerationSetting>(s => s.GetRequiredService<PreferencesOcrAcceleration>());
        services.AddSingleton<Engines.Images.ImageBackendSelector>();
        services.AddSingleton<Catalog.IHardwareSnapshotProvider, Catalog.HardwareSnapshotProvider>();

        // 0.1.17 (one pipeline, local and online models mixed): every model is an IModel; a local one on the graphics card is used only inside
        // a lease of the one coordinator, which unloads the previous model and measures the free memory first.
        services.AddSingleton<Core.Hardware.IVramProbe, Engines.Hardware.VramProbe>();
        // 0.1.18: every handover checks the memory first (3 s after an unload, again 2.5 s later, then the user's Retry / Cancel question).
        services.AddSingleton(MemoryWaitOptions.Default);
        services.AddSingleton<IMemoryShortfallHandler, Dialogs.MemoryShortfallDialog>();
        services.AddSingleton<IMemoryNotices, Memory.MemoryNoticeLog>();
        services.AddSingleton<IMemoryWaiter, MemoryWaiter>();
        services.AddSingleton<IModelDirectory, ModelDirectory>();
        services.AddSingleton<IGpuCoordinator, GpuCoordinator>();
        services.AddSingleton<ILocalModelSource, Engines.Images.SdCppModelSource>();
        // The Python voices' source comes first: the speech worker's source takes every other local voice.
        services.AddSingleton<ILocalModelSource, Speech.Python.PythonModelSource>();
        services.AddSingleton<ILocalModelSource, Speech.Speech.WorkerModelSource>();
        services.AddSingleton<Engines.Tools.ToolInstaller>();
        services.AddSingleton<Core.Tools.IToolInstaller>(s => s.GetRequiredService<Engines.Tools.ToolInstaller>());
        services.AddSingleton<Core.Tools.IToolLocator>(s => s.GetRequiredService<Engines.Tools.ToolInstaller>());
        services.AddSingleton<Core.Processes.IChildProcessGuard>(s => s.GetRequiredService<Engines.Processes.ChildProcessGuardBase>());
        services.AddSingleton<Engines.Engines.ChromeLocator>();
        services.AddSingleton<Engines.Engines.SampleRender>();
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.HyperFramesEngine>();
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.RemotionEngine>();
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.RevideoEngine>();
        services.AddSingleton<Core.Engines.IThreeLibrary, Engines.Engines.ThreeLibrary>(); // 1 Dec 2026: three.js, the Three.js engine's package
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.ThreeJsEngine>();
        // Everything a chosen model can need on this computer (installed when a process that uses it starts, after one confirmation).
        services.AddSingleton<Core.Components.IComponentSource, Engines.Components.EngineComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Components.VoiceComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Components.EmbeddingComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Components.PythonComponentSource>();
        // 0.1.20: the app's own Ollama copy ("Ollama (TM Concept)"), installed and run by the app on a port of its own, with its own models
        // folder; never the user's Ollama. The program and every model are components (downloaded only after a confirmation); the server
        // starts on the first use and ends with the app; its models take the graphics card like every local model.
        services.AddSingleton(new Core.AppOllama.AppOllamaLayout(Path.Combine(paths.ToolsDirectory, "ollama-models"), Path.Combine(paths.ToolsDirectory, "ollama-home")));
        services.AddSingleton<Core.AppOllama.AppModelStore>();
        services.AddSingleton<Core.AppOllama.AppModelRegistry>();
        services.AddSingleton<Engines.AppOllama.AppOllamaComponent>();
        services.AddSingleton<Core.AppOllama.IAppOllamaRuntime>(s => s.GetRequiredService<Engines.AppOllama.AppOllamaComponent>());
        services.AddSingleton<Core.Components.IComponentSource, Engines.AppOllama.AppOllamaComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Core.AppOllama.AppModelComponentSource>();
        services.AddSingleton<Core.AppOllama.IAppOllamaLauncher, Engines.AppOllama.AppOllamaLauncher>();
        services.AddSingleton<Core.AppOllama.AppOllamaServer>();
        services.AddSingleton<Core.AppOllama.IAppOllamaServer>(s => s.GetRequiredService<Core.AppOllama.AppOllamaServer>());
        services.AddSingleton<ILocalModelSource, Core.AppOllama.AppOllamaModelSource>();
        services.AddSingleton<IResidentModelSweep, Core.AppOllama.AppOllamaResidentSweep>();
        services.AddSingleton<Core.Components.IInstallRecord>(s => new Components.InstallRecordFile(paths, Logging.AppIdentity.ShortVersion,
            s.GetRequiredService<TimeProvider>(), s.GetRequiredService<ILogger<Components.InstallRecordFile>>()));
        services.AddSingleton<Core.Components.IInstallJournal, Components.InstallJournalFile>();
        services.AddSingleton<Core.Components.ComponentPlanner>();
        services.AddSingleton<Components.ComponentInstallFlow>();
        services.AddSingleton<Components.IModelStartGate, Components.ModelStartGate>();
        // S3 (B11): every set of terms asked once, in their order, through the gate only; the answers in one set (AppSettings.AcceptedLicenses).
        services.AddSingleton<Components.ILicenseTerms, Components.RemotionLicenseTerms>();
        services.AddSingleton<Components.ILicenseTerms, Components.ModelLicenseTerms>();
        services.AddSingleton<Components.ILicenseTerms, Components.SupertonicLicenseTerms>();
        services.AddSingleton<Components.IComponentWorkGate, Components.ComponentWorkGate>();
        AddDocuments(services);
        AddDesktop(services);
        overrides?.Invoke(services);
        services.AddSingleton(s =>
        {
            var locator = new ViewLocator(s.GetRequiredService<Core.Diagnostics.IStepTimer>());
            foreach (var registration in s.GetServices<IViewRegistration>())
            {
                registration.Register(locator);
            }

            return locator;
        });
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    /// <summary>
    /// "Belgelerim" and the sources of the concept page (0.1.21; "Araştırmadan" 0.1.22, <see cref="AddResearch"/>): the readers of each file kind, the web page and Wikipedia fetchers,
    /// the meaning model (a component, downloaded after a confirmation) and the keyword search, the library, the documents source and "Find
    /// topics". The concept generator picks the source that takes the page's brief; the page only fills the brief from the user's choices.
    /// </summary>
    private static void AddDocuments(IServiceCollection services)
    {
        services.AddSingleton<IConceptSource, TopicConceptSource>();
        services.AddSingleton<IConceptSource, IdeaConceptSource>();
        services.AddSingleton<IConceptSource, Core.Documents.DocumentConceptSource>();
        services.AddSingleton<TMConcept.Documents.Web.INetworkAddressPolicy, TMConcept.Documents.Web.PublicNetworkPolicy>();
        services.AddSingleton(s => TMConcept.Documents.Web.DocumentTransport.Network(s.GetRequiredService<TMConcept.Documents.Web.INetworkAddressPolicy>()));
        services.AddSingleton<TMConcept.Documents.Extractors.ITextFileReader, TMConcept.Documents.Extractors.TextFileReader>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.PdfExtractor>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.DocxExtractor>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.PlainTextExtractor>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.MarkdownExtractor>();
        services.AddSingleton<Core.Documents.IDocumentFetcher>(s => s.GetRequiredService<TMConcept.Documents.Web.WebPageFetcher>());
        services.AddSingleton<Core.Documents.IDocumentFetcher>(s => s.GetRequiredService<TMConcept.Documents.Web.WikipediaFetcher>());
        services.AddSingleton<TMConcept.Documents.Embeddings.E5Embedder>();
        services.AddSingleton<Core.Documents.IDocumentEmbedder>(s => s.GetRequiredService<TMConcept.Documents.Embeddings.E5Embedder>());
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Embeddings.E5ComponentSource>();
        services.AddSingleton<Core.Documents.IPassageRanker, Core.Documents.Bm25Ranker>();
        services.AddSingleton<Core.Documents.IPassageRanker, Core.Documents.CosineRanker>();
        services.AddSingleton<Core.Documents.PassageRetriever>();
        services.AddSingleton<Core.Documents.DocumentGrounder>();
        services.AddSingleton<Core.Documents.DocumentLibrary>();
        services.AddSingleton<Core.Documents.DocumentTopicFinder>();
        services.AddSingleton<Core.Documents.DocumentTextReader>();
        services.AddSingleton<Core.Documents.DocumentDigester>();

        // 0.1.25: the local OCR of scanned pages (an optional component) and its image decoder.
        services.AddSingleton<TMConcept.Documents.Ocr.IPageImageDecoder, Documents.SkiaPageImageDecoder>();
        services.AddSingleton<TMConcept.Documents.Ocr.LocalOcrEngine>();
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Ocr.LocalOcrComponentSource>();

        // 0.1.27: PDFium draws PDF pages (a component) for OCR and vision models; DirectML runs the local OCR on a free graphics card (Windows).
        services.AddSingleton<TMConcept.Documents.Pdf.IPdfiumStore, TMConcept.Documents.Pdf.PdfiumStore>();
        services.AddSingleton<TMConcept.Documents.Pdf.IPdfPageRenderer, TMConcept.Documents.Pdf.PdfiumRenderer>();
        services.AddSingleton<TMConcept.Documents.Pdf.IPageImageEncoder, Documents.SkiaPageImageEncoder>();
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Pdf.PdfiumComponentSource>();
        services.AddSingleton<TMConcept.Documents.Ocr.IDirectMlRuntimeStore, TMConcept.Documents.Ocr.DirectMlRuntimeStore>();
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Ocr.DirectMlRuntimeComponentSource>();
        services.AddSingleton<TMConcept.Documents.Ocr.DirectMlOcrNetworkFactory>();
        services.AddSingleton<TMConcept.Documents.Ocr.OcrGpuModel>();
        AddResearch(services);
    }

    /// <summary>
    /// "Araştırmadan" (0.1.22): the fourth source of the concept page and its backends. Wikipedia, Wikidata and the user's addresses are
    /// the app's own fetch-based research (no paid search of the model providers); Tavily needs the user's own key; the user's MCP servers
    /// (advanced, off by default) are reached through the app's minimal MCP client. Nothing here downloads a model.
    /// </summary>
    private static void AddResearch(IServiceCollection services)
    {
        services.AddSingleton<IConceptSource, Core.Research.ResearchConceptSource>();
        services.AddSingleton<Core.Research.ResearchRun>();
        services.AddSingleton<TMConcept.Documents.Web.IReadableText, TMConcept.Documents.Web.ReadableText>();
        services.AddSingleton<TMConcept.Documents.Web.WebPageFetcher>();
        services.AddSingleton<TMConcept.Documents.Web.WikipediaFetcher>();
        services.AddSingleton<TMConcept.Documents.Research.WikipediaResearchBackend>();
        services.AddSingleton<TMConcept.Documents.Research.WikidataResearchBackend>();
        services.AddSingleton<TMConcept.Documents.Research.UrlResearchBackend>();
        services.AddSingleton<TMConcept.Documents.Research.TavilyResearchBackend>();
        services.AddSingleton(TMConcept.Documents.Mcp.McpHttpTransport.Network);
        services.AddSingleton<TMConcept.Documents.Mcp.McpConnector>();
        services.AddSingleton<TMConcept.Documents.Research.ResearchBackendSet>();
    }

    private static void AddStorage(IServiceCollection services, IOsModule os)
    {
        services.AddSingleton<DatabaseKey>();
        services.AddSingleton(KdfParameters.Default);
        services.AddSingleton<UiMasterPassword>();
        services.AddSingleton<IMasterPasswordSource>(s => s.GetRequiredService<UiMasterPassword>());
        services.AddSingleton<IKeyProtector, PasswordKeyProtector>();
        os.Register(services);
        new TMConcept.Storage.Composition.StorageModule().Register(services);
        services.AddSingleton<Core.Settings.ISettingsWriteNotice>(s => s.GetRequiredService<ConceptDatabase>().Writes);
        services.AddSingleton<ISettingsStore, SettingsStore>();
        services.AddSingleton<IProfileStore, ProfileStore>();
        services.AddSingleton<IConceptStore, ConceptStore>();
        services.AddSingleton<Core.Concepts.IConceptWriteNotice>(s => s.GetRequiredService<ConceptDatabase>().ConceptWrites);
        services.AddSingleton<Core.Concepts.IConceptBoard, Core.Concepts.ConceptBoard>();
        services.AddSingleton<IRunStore, RunStore>();
        services.AddSingleton<IQueueStore, QueueStore>();
        services.AddSingleton<IVideoStore, VideoStore>();
        services.AddSingleton<IVideoRatingStore, VideoRatingStore>();
        services.AddSingleton<IVideoRater, VideoRater>();
        services.AddSingleton<Core.Styles.IVideoStyleStore, VideoStyleStore>();
        // S1: a profile's video page choices in their own table, one store per kind.
        services.AddSingleton<Core.Profiles.IProfileChoiceRows, ProfileChoiceRows>();
        services.AddSingleton<Core.Profiles.IProfileChoiceStore<Core.Styles.TemplateChoice>, Core.Styles.TemplateChoiceStore>();
        services.AddSingleton<Core.Profiles.IProfileChoiceStore<Core.Styles.VideoLook>, Core.Styles.VideoLookStore>();
        services.AddSingleton<Core.Profiles.IProfileChoiceStore<Core.Styles.VideoMedia>, Core.Styles.VideoMediaStore>();
        services.AddSingleton<Core.Styles.IVideoPaletteStore, VideoPaletteStore>();
        services.AddSingleton<IApiKeyStore, ApiKeyStore>();
        services.AddSingleton<IStepModelStore, StepModelStore>();
        services.AddSingleton<Core.Pronunciation.IPronunciationStore, PronunciationStore>();
        services.AddSingleton<Core.Speech.IVoiceSampleStore, VoiceSampleStore>();
        services.AddSingleton<ITopicSuggestionStore, TopicSuggestionStore>();
        services.AddSingleton<IConceptWishStore, ConceptWishStore>();
        services.AddSingleton<Core.Concepts.IPromptMemorySource, Core.Concepts.PromptMemorySource>();
        services.AddSingleton<Core.Concepts.ITopicClassifier, Core.Concepts.TopicClassifier>();
        services.AddSingleton<Core.Concepts.ITopicHistorySource, Core.Concepts.TopicHistorySource>();
        services.AddSingleton<Core.Interest.IInterestReader, Core.Interest.InterestReader>();
        services.AddSingleton<IEmbeddingStore, EmbeddingStore>();
        services.AddSingleton<Core.Documents.IDocumentStore, DocumentStore>();
        services.AddSingleton<Core.Documents.IDocumentPageStore>(s => (DocumentStore)s.GetRequiredService<Core.Documents.IDocumentStore>());
        // Local servers (package B): kept as settings rows, no table of their own.
        services.AddSingleton<Core.Endpoints.IEndpointStore, EndpointStore>();
        services.AddSingleton<ISignInStore, SignInStore>();
        services.AddSingleton<Core.Speech.IAccountVoiceCache, AccountVoiceCache>();
    }

    private static void AddDesktop(IServiceCollection services)
    {
        services.AddSingleton<AppSession>();
        services.AddSingleton<ConceptEvents>();
        services.AddSingleton<Core.Concepts.ConceptGenerator>();
        services.AddSingleton<Core.Concepts.IFocusSource, Core.Concepts.EmbeddedFocusSource>();
        services.AddSingleton<Core.Concepts.TopicSuggester>();
        services.AddSingleton<Core.Concepts.ConceptEditor>();
        services.AddSingleton<ShellLauncher>();
        services.AddSingleton<IShellLauncher>(s => s.GetRequiredService<ShellLauncher>());
        services.AddSingleton<WindowHost>();
        services.AddSingleton<FileDialogs>();
        services.AddSingleton<ActivityLog>();
        services.AddSingleton<IActivityLog>(s => s.GetRequiredService<ActivityLog>());
        services.AddSingleton<IActivityFeed>(s => s.GetRequiredService<ActivityLog>());
        services.AddSingleton<Work.WorkStatus>();
        services.AddSingleton<Work.SpendingMeter>();
        services.AddSingleton<ToastNotifier>();
        services.AddSingleton<INotifier>(s => s.GetRequiredService<ToastNotifier>());
        services.AddSingleton<AppStartup>();
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<Diagnostics.IFrameProbe, Diagnostics.DispatcherFrameProbe>();
        services.AddTransient<FirstRunViewModel>();
        services.AddTransient<UnlockViewModel>();

        // The one order of every model list (0.1.60): what runs here, online, red last.
        services.AddSingleton<IModelListOrder, ModelListOrder>();
        // One set of model pickers per page that uses models (Generate concepts, Concept → video, Profile).
        services.AddTransient<StepPickerViewModel>();
        services.AddTransient<VersionEditorViewModel>();
        services.AddTransient<TimeNotesViewModel>();
        services.AddTransient<PlanReviewViewModel>();
        services.AddTransient<ProductionChecklistViewModel>();
        // S3 (28 Nov 2026, B9): how every model list reads a model on this computer, one fit class per kind of model.
        services.AddSingleton<Catalog.IModelFit, Catalog.ImageModelFit>();
        services.AddSingleton<Catalog.IModelFit, Catalog.SpeechModelFit>();
        services.AddSingleton<Catalog.IModelFit, Catalog.AppOllamaModelFit>();
        services.AddSingleton<Catalog.IModelFit, Catalog.MusicModelFit>();
        services.AddSingleton<Catalog.IModelOptionFactory, Catalog.ModelOptionFactory>();
        services.AddSingleton<Core.Pipeline.IVideoStepSet, Core.Pipeline.VideoStepSet>();
        // S3 (B8): the music forms' parts (the model choice shared by the music page and the video page, the library, the reference video).
        services.AddSingleton<Music.IMusicChoiceText, Music.MusicChoiceText>();
        services.AddSingleton<Music.IMusicModelList, Music.MusicModelList>();
        services.AddSingleton<Dialogs.IFilePicker, Dialogs.FilePicker>();
        services.AddSingleton<Components.MediaToolInstaller>();
        services.AddSingleton<Components.IMusicLibraryInstaller>(s => s.GetRequiredService<Components.MediaToolInstaller>());
        services.AddSingleton<Components.IReferenceToolsInstaller>(s => s.GetRequiredService<Components.MediaToolInstaller>());
        services.AddSingleton<IMusicFormFactory, MusicFormFactory>();
        services.AddSingleton<IMusicProgressText, MusicProgressText>();
        // S1 (28 Nov 2026): the video page's choices that change the video, one section each (the page and the settings provider share them).
        AddVideoChoice<VideoTemplateChoiceViewModel, VideoTemplateChoiceView>(services);
        AddVideoChoice<VideoLookViewModel, VideoLookView>(services);
        AddVideoChoice<VideoMediaViewModel, VideoMediaView>(services);

        // The concept page's parts: the page (a singleton) gets its own bar, runner, sections and detail panel; status changes: one service.
        services.AddSingleton<Concepts.ConceptActions>();
        services.AddTransient<Concepts.ConceptRunner>();
        services.AddTransient<ConceptSettingsViewModel>();
        services.AddTransient<TopicSectionViewModel>();
        services.AddTransient<IdeaSectionViewModel>();
        services.AddTransient<DocumentSectionViewModel>();
        services.AddTransient<ResearchSectionViewModel>();
        services.AddTransient<DocumentLibraryViewModel>();
        services.AddTransient<ConceptDetailViewModel>();
        services.AddSingleton<Dialogs.IApiKeyDialog, Dialogs.ApiKeyDialog>();

        // Local servers (package B): the form on Settings → API keys that adds them.
        services.AddSingleton<EndpointEditorViewModel>();
        services.AddSingleton<GoogleSignInViewModel>();
        services.AddSingleton<Dialogs.IConfirmDialog, Dialogs.ConfirmDialog>();
        services.AddSingleton<Dialogs.IInstallDialog, Dialogs.InstallDialog>();
        // Package C (version change): after a new app version the installed components are updated, reinstalled or left for later.
        services.AddSingleton<Dialogs.IUpdateDialog, Dialogs.UpdateDialog>();
        services.AddSingleton(Updates.UpdateTransport.Network);
        services.AddSingleton<Updates.ReleaseFeed>();
        services.AddSingleton<Updates.SelfReplacer>();
        services.AddSingleton<Updates.IAppRestarter, Updates.AppRestarter>();
        services.AddSingleton<Updates.AppUpdater>();

        // Two editions (0.1.26): installed by Setup (Velopack; Program.Main registers what Velopack found) or the portable program.
        services.AddSingleton<Updates.IAppEdition>(_ => Updates.VelopackEdition.Current());
        services.AddSingleton<Updates.IInstalledUpdates, Updates.VelopackUpdates>();
        services.AddSingleton<Updates.ISetupLauncher, Updates.SetupLauncher>();
        services.AddSingleton<Updates.InstalledCopy>();
        services.AddSingleton<Updates.EditionInstaller>();

        // The repository's model catalog (0.1.26): checked, added at start from the kept copy, read again daily in the background.
        services.AddSingleton<Catalog.RemoteCatalogReader>();
        services.AddSingleton<Catalog.RemoteCatalogUpdater>();
        services.AddSingleton<Dialogs.IAppUpdateDialog, Dialogs.AppUpdateDialog>();
        services.AddSingleton<Dialogs.IWhatsNewDialog, Dialogs.WhatsNewDialog>();
        services.AddSingleton<Components.ComponentReinstaller>();
        services.AddSingleton<Components.InstallResume>();

        // The storage manager (Settings → Storage): components, leftovers and orphans as rows, who uses them, and a permanent removal.
        services.AddSingleton<Core.DiskSpace.IComponentUsage, Core.DiskSpace.ComponentUsage>();
        services.AddSingleton<Core.DiskSpace.IDiskItemSource, Core.DiskSpace.ComponentDiskSource>();
        services.AddSingleton<Core.DiskSpace.IDiskItemSource, DiskSpace.LeftoverDiskSource>();
        services.AddSingleton<Core.DiskSpace.IDiskItemSource, DiskSpace.DocumentDiskSource>();
        services.AddSingleton<Core.DiskSpace.IDiskItemSource, DiskSpace.LibraryOrphanSource>();
        services.AddSingleton<Core.DiskSpace.IDiskItemSource, DiskSpace.VideoOnlyDiskSource>();
        services.AddSingleton<Core.Videos.IVersionTrimmer, Core.Videos.VersionTrimmer>();
        services.AddSingleton<DiskSpace.PermanentDiscard>();
        services.AddSingleton<Core.DiskSpace.IFolderDiscard>(sp => sp.GetRequiredService<DiskSpace.PermanentDiscard>());
        services.AddSingleton<Core.DiskSpace.IKeepingWipe, Core.DiskSpace.KeepingWipe>();
        services.AddSingleton<Core.DiskSpace.ILeftoverSweep, Core.DiskSpace.LeftoverSweep>();
        services.AddSingleton<Core.DiskSpace.IWorkFolderRemover, Core.DiskSpace.WorkFolderRemover>();
        services.AddSingleton<DiskSpace.ILeftoverSweeper, DiskSpace.LeftoverSweeper>();
        services.AddSingleton<DiskSpace.IDiskCleaner, DiskSpace.DiskCleaner>();
        services.AddSingleton<DiskSpace.IOrphanFileCheck, DiskSpace.OrphanFileCheck>();
        services.AddSingleton<VersionCheck>();
        services.AddSingleton<IStartUpdateOffer, StartUpdateOffer>();
        services.AddSingleton<WhatsNewCheck>();

        services.AddSingleton<Reports.SystemReport>();
        services.AddSingleton<Reports.ReportNames>();
        services.AddSingleton<Reports.ProblemReport>();
        services.AddTransient<LogViewerViewModel>();
        services.AddSingleton<Func<LogViewerViewModel>>(s => () => s.GetRequiredService<LogViewerViewModel>());
        services.AddSingleton<Dialogs.ILogViewer, Dialogs.LogViewer>();
        services.AddTransient<ReportProblemViewModel>();
        services.AddSingleton<Func<ReportProblemViewModel>>(s => () => s.GetRequiredService<ReportProblemViewModel>());
        services.AddSingleton<Dialogs.IReportDialog, Dialogs.ReportDialog>();
        AddChannelInspiration(services);
        services.AddSingleton<Engines.Playback.IMediaPlayback, Engines.Playback.FfmpegPlayback>();

        // One player for the pages that show made videos (Concept → video, Produced): one page is on screen at a time and each closes it
        // when it is left. The made-video rows and their files are one service for both; every running video gets its own stage list.
        services.AddSingleton<PlayerViewModel>();
        services.AddSingleton<Videos.VideoRows>();
        services.AddSingleton<Videos.VideoFiles>();
        services.AddSingleton<Videos.IMusicFileCheck, Videos.MusicFileCheck>();
        // How each step of a video run is drawn in the stage list (S5 of the code layout report, B19), one descriptor per step.
        services.AddSingleton<Videos.IVideoStepView, Videos.PrepareStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.SpeechStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.ImagesStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.TimingStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.CodeStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.RenderStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.QualityStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.MuxStepView>();
        services.AddSingleton<Videos.IVideoStepView, Videos.SaveStepView>();
        services.AddTransient<ProductionProgressViewModel>();
        services.AddSingleton<Func<ProductionProgressViewModel>>(s => () => s.GetRequiredService<ProductionProgressViewModel>());
        AddPage<ConceptsViewModel, ConceptsView>(services);
        AddPage<VideoViewModel, VideoView>(services);
        AddPage<MusicViewModel, MusicView>(services);
        AddPage<ProducedViewModel, ProducedView>(services);
        AddPage<TrashViewModel, TrashView>(services);
        AddPage<ProfileViewModel, ProfileView>(services);
        AddPage<SettingsViewModel, SettingsView>(services);
        // The settings page builds its sections the first time it is shown (less memory at start).
        services.AddSingleton<Func<IEnumerable<SettingsSectionBase>>>(s => () => s.GetServices<SettingsSectionBase>());
        AddSection<GeneralSettingsViewModel, GeneralSettingsView>(services);
        AddSection<KeysSettingsViewModel, KeysSettingsView>(services);
        AddSection<ResearchSettingsViewModel, ResearchSettingsView>(services);
        AddSection<StorageSettingsViewModel, StorageSettingsView>(services);
        AddSection<LocalAiSettingsViewModel, LocalAiSettingsView>(services);
        AddSection<VideoStylesSettingsViewModel, VideoStylesSettingsView>(services);
        AddSection<VoiceSettingsViewModel, VoiceSettingsView>(services);
        AddSection<BackupSettingsViewModel, BackupSettingsView>(services);
        AddSection<AboutSettingsViewModel, AboutSettingsView>(services);
    }

    /// <summary>
    /// "Kanaldan esinlen" (0.1.53): yt-dlp lists a channel's public details, the reference measure measures its samples, the channel photo is one
    /// HTTPS request, and one call of the concept step's model writes the channel content; the window makes a new profile and template.
    /// </summary>
    private static void AddChannelInspiration(IServiceCollection services)
    {
        services.AddSingleton<Core.Channels.IChannelLister, Engines.References.YtDlpChannelLister>();
        services.AddSingleton<Core.Channels.IChannelPhotoFetcher, Providers.Channels.ChannelPhotoClient>();
        services.AddSingleton<Core.Channels.IChannelInspirer, Core.Channels.ChannelInspirer>();
        services.AddSingleton<Core.Channels.IChannelStyleWriter, Core.Channels.ChannelStyleWriter>();
        services.AddSingleton<Core.Channels.IChannelTemplateCreator, Core.Channels.ChannelTemplateCreator>();
        services.AddTransient(s => new ChannelInspirationServices(s.GetRequiredService<Core.Channels.IChannelInspirer>(),
            s.GetRequiredService<Core.Channels.IChannelStyleWriter>(), s.GetRequiredService<Core.Channels.IChannelTemplateCreator>(),
            () => EnsureChannelToolsAsync(s), token => ChannelModelAsync(s, token), s.GetRequiredService<IActivityLog>(), s.GetRequiredService<TimeProvider>(),
            s.GetRequiredService<Core.Frames.IFrameShapeCatalog>()));
        services.AddTransient<ChannelInspirationViewModel>();
        services.AddSingleton<Func<ChannelInspirationViewModel>>(s => () => s.GetRequiredService<ChannelInspirationViewModel>());
        services.AddSingleton<Dialogs.IChannelInspirationDialog, Dialogs.ChannelInspirationDialog>();
    }

    /// <summary>ffmpeg and yt-dlp for "Kanaldan esinlen", installed through the app's install flow after one confirmation; true when ready.</summary>
    private static async Task<bool> EnsureChannelToolsAsync(IServiceProvider services)
    {
        var outcome = await services.GetRequiredService<Components.ComponentInstallFlow>().EnsureAsync(
            [Core.Components.ComponentCodes.Ffmpeg, Core.Components.ComponentCodes.VideoDownloader], "install.purpose.channel", null, CancellationToken.None).ConfigureAwait(true);
        return outcome.Ready;
    }

    /// <summary>The text model of "Kanaldan esinlen": the concept step's choice of the selected profile (the model is chosen per step); null when there is
    /// no profile, the step is off or its model is not ready (then only the numbers are drafted).</summary>
    private static async Task<ResolvedModel?> ChannelModelAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        if (services.GetRequiredService<AppSession>().Profile is not { } profile)
        {
            return null;
        }

        var resolver = services.GetRequiredService<StepModelResolver>();
        var choice = await resolver.ChoiceAsync(Core.Pipeline.PipelineSteps.Concepts, profile.Id, cancellationToken).ConfigureAwait(false);
        if (StepModelResolver.IsOff(choice))
        {
            return null;
        }

        try
        {
            var model = await resolver.ResolveAsync(Core.Pipeline.PipelineSteps.Concepts, choice, cancellationToken).ConfigureAwait(false);
            return model.Model.Capabilities.HasFlag(ModelCapability.Chat) ? model : null;
        }
        catch (ModelNotReadyException)
        {
            return null;
        }
    }

    /// <summary>Registers a local music family's generator (S8): one instance, both the sound generator of its models and the family the components are
    /// made for, so a family is offered exactly when its generator is registered.</summary>
    internal static void AddLocalMusicFamily<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TGenerator>(
        IServiceCollection services)
        where TGenerator : class, Core.Music.IAudioGenerator, Speech.Music.ILocalMusicFamilyGenerator
    {
        services.AddSingleton<TGenerator>();
        services.AddSingleton<Core.Music.IAudioGenerator>(s => s.GetRequiredService<TGenerator>());
        services.AddSingleton<Speech.Music.ILocalMusicFamilyGenerator>(s => s.GetRequiredService<TGenerator>());
    }

    /// <summary>Registers a page (a tab of the main window) and its view.</summary>
    internal static void AddPage<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage, TView>(IServiceCollection services)
        where TPage : PageViewModelBase
        where TView : Avalonia.Controls.Control, new()
    {
        services.AddSingleton<TPage>();
        services.AddSingleton<PageViewModelBase>(s => s.GetRequiredService<TPage>());
        // One view per page for the whole run (0.1.40): a page change shows the kept view again.
        services.AddSingleton<IViewRegistration>(new ViewRegistration<TPage, TView>(cache: true));
    }

    /// <summary>
    /// Registers a choice section of the video page and its view (S1): one instance for the whole run, shared by the page (shown, loaded,
    /// saved) and the settings provider (its part of a video's settings), so the preview reads what the page shows.
    /// </summary>
    internal static void AddVideoChoice<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSection, TView>(
        IServiceCollection services)
        where TSection : class, IVideoChoiceSection
        where TView : Avalonia.Controls.Control, new()
    {
        services.AddSingleton<TSection>();
        services.AddSingleton<IVideoChoiceSection>(s => s.GetRequiredService<TSection>());
        services.AddSingleton<Core.Styles.IVideoChoiceSource>(s => s.GetRequiredService<TSection>());
        services.AddSingleton<IViewRegistration>(new ViewRegistration<TSection, TView>());
    }

    /// <summary>Registers a settings section (a tab of the settings page) and its view.</summary>
    internal static void AddSection<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSection, TView>(
        IServiceCollection services)
        where TSection : SettingsSectionBase
        where TView : Avalonia.Controls.Control, new()
    {
        services.AddSingleton<TSection>();
        services.AddSingleton<SettingsSectionBase>(s => s.GetRequiredService<TSection>());
        services.AddSingleton<IViewRegistration>(new ViewRegistration<TSection, TView>(cache: true));
    }
}
