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
using TMConcept.Desktop.Music;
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

/// <summary>
/// The catalogs the prompts read (0.1.88, big classes 3: was part of DesktopServices.Build): the scene format, the tempos, the picture
/// shapes, the video lengths, the content kinds and prompt styles, the concept types and the weighted interest, the image prompt context, the
/// voice tone, the motions and the reference tempo mapper; each list a class per entry (a new entry is a new registration here).
/// </summary>
public sealed class PromptCatalogsModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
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

        // 0.1.89 (orientation prep): a job's direction and target length, read by video, plan and concept code only through this one
        // contract; 0.1.90: the concept's shape (the direction and length are the job's own).
        services.AddSingleton<Core.Videos.IJobShape, Core.Videos.ConceptJobShape>();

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
    }
}
