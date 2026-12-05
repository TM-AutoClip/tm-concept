using Microsoft.Extensions.DependencyInjection;
using TMConcept.Core.Deletion;
using TMConcept.Core.Documents;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The services of the rest of Core that code layout 3 (0.1.86) bound to interfaces or made of static classes, in one place, so the app's
/// container list does not grow with each of them: the deletes, the document library and its readers, the memory shortfall scope and the
/// static classes that became services. The order here does not matter (nothing here is a list whose order counts).
/// </summary>
public sealed class CoreServicesModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // 0.1.28: deleting something deletes everything it generated, for good (files first, the record after).
        services.AddSingleton<IVideoDeletion, VideoDeletion>();
        services.AddSingleton<IConceptDeletion, ConceptDeletion>();
        services.AddSingleton<IProfileDeletion, ProfileDeletion>();
        services.AddSingleton<ILibraryPruner, LibraryPruner>();

        // The documents (0.1.24): retrieval, grounding, the library, topics, text of scanned pages and the digest.
        services.AddSingleton<IPassageRetriever, PassageRetriever>();
        services.AddSingleton<IDocumentGrounder, DocumentGrounder>();
        services.AddSingleton<IDocumentLibrary, DocumentLibrary>();
        services.AddSingleton<IDocumentTopicFinder, DocumentTopicFinder>();
        services.AddSingleton<IDocumentTextReader, DocumentTextReader>();
        services.AddSingleton<IDocumentDigester, DocumentDigester>();

        // Night mode: one scope for the queue that opens it and the memory waiter that reads it (0.1.18).
        services.AddSingleton<IMemoryShortfallScope, MemoryShortfallScope>();

        // The content language of the work: one answer for the pages and services (no "tr" branches of their own).
        services.AddSingleton<Core.Profiles.IContentLanguageProvider, Core.Profiles.ContentLanguageProvider>();

        // Plan 0.1.91: the direction chosen on top of the pages, one per profile (kept as the profile's last chosen direction).
        services.AddSingleton<Core.Profiles.IShapeSelection, Core.Profiles.ShapeSelection>();

        // Plan 0.1.92: which direction a concept and a made video belong to, and the profile and direction a choice is kept under; the
        // "copy the other direction's models" of the model bars.
        services.AddSingleton<Core.Profiles.IShapeMembership, Core.Profiles.ShapeMembership>();
        services.AddSingleton<Core.Profiles.IChoiceScopes, Core.Profiles.ChoiceScopes>();
        services.AddSingleton<Core.Models.IStepModelCopy, Core.Models.StepModelCopy>();

        // The text helpers of the spoken text (were static classes): Turkish letters, suffix harmony and numbers, Roman numerals, English
        // numbers, and the built-in pronunciations.
        services.AddSingleton<Core.Text.ITurkishLetters, Core.Text.TurkishLetters>();
        services.AddSingleton<Core.Text.ITurkishHarmony, Core.Text.TurkishHarmony>();
        services.AddSingleton<Core.Text.ITurkishNumbers, Core.Text.TurkishNumbers>();
        services.AddSingleton<Core.Text.IRomanNumerals, Core.Text.RomanNumerals>();
        services.AddSingleton<Core.Text.IEnglishNumbers, Core.Text.EnglishNumbers>();
        services.AddSingleton<Core.Pronunciation.IBuiltInPronunciations, Core.Pronunciation.BuiltInPronunciations>();

        // Subtitles by the breath of the speech (0.1.48): the folding of script and heard text, the aligner, the pause grouper, whisper.cpp's JSON.
        services.AddSingleton<Core.Subtitles.IAlignmentText, Core.Subtitles.AlignmentText>();
        services.AddSingleton<Core.Subtitles.IWordAligner, Core.Subtitles.WordAligner>();
        services.AddSingleton<Core.Subtitles.IPauseGrouper, Core.Subtitles.PauseGrouper>();
        services.AddSingleton<Core.Subtitles.IWhisperJson, Core.Subtitles.WhisperJson>();

        // Former static classes of the app's Ollama copy, the documents, research, voices, duplicates and the player.
        services.AddSingleton<Core.AppOllama.IAppOllamaPorts, Core.AppOllama.AppOllamaPorts>();
        services.AddSingleton<IDocumentTopicParser, DocumentTopicParser>();
        services.AddSingleton<IPageTextQuality, PageTextQuality>();
        services.AddSingleton<Core.Research.IResearchPlanner, Core.Research.ResearchPlanner>();
        services.AddSingleton<Core.Speech.IWaveTempo, Core.Speech.WaveTempo>();
        services.AddSingleton<Core.Duplicates.ISemanticCheck, Core.Duplicates.SemanticCheck>();
        services.AddSingleton<Core.Playback.IFrameScheduler, Core.Playback.FrameScheduler>();
        services.AddSingleton<Core.Duplicates.IDuplicateCheck, Core.Duplicates.DuplicateCheck>();
        services.AddSingleton<Core.Concepts.IConceptOutputBudget, Core.Concepts.ConceptOutputBudget>();
        services.AddSingleton<Core.Concepts.IConceptResponseParser, Core.Concepts.ConceptResponseParser>();
        services.AddSingleton<Core.Templates.ITemplateApplier, Core.Templates.TemplateApplier>();
        services.AddSingleton<Core.Music.IMusicAssetEntries, Core.Music.MusicAssetEntries>();
        services.AddSingleton<Core.Music.IMusicPromptBuilder, Core.Music.MusicPromptBuilder>();
        services.AddSingleton<Core.Videos.IProductionChecklist, Core.Videos.ProductionChecklist>();
        services.AddSingleton<Core.Images.IImagePromptBuilder, Core.Images.ImagePromptBuilder>();
        services.AddSingleton<Core.Speech.INarrationSilence, Core.Speech.NarrationSilence>();
        services.AddSingleton<Core.Engines.IImageUseCheck, Core.Engines.ImageUseCheck>();

        // 0.1.88 (big classes 3): the last former static classes that decide or do disk work — the app's Ollama model set and advisor, a
        // component's folder check, the bytes on disk, the engine code check and progress lines, the readable text measure, the video fonts.
        services.AddSingleton<Core.AppOllama.IAppModelSet, Core.AppOllama.AppModelSet>();
        services.AddSingleton<Core.AppOllama.IAppModelAdvisor, Core.AppOllama.AppModelAdvisor>();
        services.AddSingleton<Core.Components.IComponentFolders, Core.Components.ComponentFolders>();
        services.AddSingleton<Core.DiskSpace.IDiskSizes, Core.DiskSpace.DiskSizes>();
        services.AddSingleton<Core.Engines.IEngineCodeCheck, Core.Engines.EngineCodeCheck>();
        services.AddSingleton<Core.Engines.IEngineProgressParser, Core.Engines.EngineProgressParser>();
        services.AddSingleton<Core.Styles.ITextBackdrop, Core.Styles.TextBackdrop>();
        services.AddSingleton<Core.Styles.IVideoFontFiles, Core.Styles.VideoFontFiles>();
        // 0.1.88 (big classes 3): the last former static classes that decide or touch the disk.
        services.AddSingleton<Core.Videos.IQualityRules, Core.Videos.QualityRules>();
        services.AddSingleton<Core.References.IReferenceCameraMeasure, Core.References.ReferenceCameraMeasure>();
        services.AddSingleton<Core.References.ILoudnessCurve, Core.References.LoudnessCurve>();
        services.AddSingleton<Core.References.ITensionCurve, Core.References.TensionCurve>();
        services.AddSingleton<Core.References.IReferenceProfileBuilder, Core.References.ReferenceProfileBuilder>();
        services.AddSingleton<Core.Styles.IFontFileReader, Core.Styles.FontFileReader>();
        services.AddSingleton<Core.Styles.ISystemFonts, Core.Styles.SystemFonts>();
        services.AddSingleton<Core.Styles.IStyleTypography, Core.Styles.StyleTypography>();
        services.AddSingleton<Core.Styles.IWordHighlight, Core.Styles.WordHighlight>();
        services.AddSingleton<Core.Speech.IWaveFile, Core.Speech.WaveFile>();
        services.AddSingleton<Core.Music.ILocalMusicSupport, Core.Music.LocalMusicSupport>();
        services.AddSingleton<Core.Paths.IFileCopier, Core.Paths.FileCopier>();
    }
}
