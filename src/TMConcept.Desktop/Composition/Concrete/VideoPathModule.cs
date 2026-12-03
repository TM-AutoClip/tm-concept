using Microsoft.Extensions.DependencyInjection;
using TMConcept.Core.Channels;
using TMConcept.Core.Concepts;
using TMConcept.Core.Music;
using TMConcept.Core.Plans;
using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The services of Core's video path that code layout 2 made (the plan and video code prompts' parts, the code repair requests, the work
/// folder names, the version folders, the asset record, the time notes, the stand-in picture, the quality rounds, the music file, catalog
/// and match, the prompt memory, the channel look's choices) in one place, so the app's container list does not grow with each of them.
/// The parts of a prompt are written in their own order, so the order here does not matter.
/// </summary>
public sealed class VideoPathModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IPlanUserSection, PlanUserVideoSection>();
        services.AddSingleton<IPlanUserSection, PlanUserPartSection>();
        services.AddSingleton<IPlanUserSection, PlanUserLookSection>();
        services.AddSingleton<IPlanUserSection, PlanUserReferenceSection>();
        services.AddSingleton<IPlanUserSection, PlanUserPitfallsSection>();
        services.AddSingleton<IPlanUserSection, PlanUserScenesSection>();
        services.AddSingleton<IPlanUserSection, PlanUserEndSection>();
        services.AddSingleton<IPlanPromptSection, PlanBasicsSection>();
        services.AddSingleton<IPlanPromptSection, PlanFrameSection>();
        services.AddSingleton<IPlanPromptSection, PlanLengthSection>();
        services.AddSingleton<IPlanPromptSection, PlanKindSection>();
        services.AddSingleton<IPlanPromptSection, PlanMotionSection>();
        services.AddSingleton<IPlanPromptSection, PlanPaceSection>();
        services.AddSingleton<IPlanPromptSection, PlanMusicSection>();
        services.AddSingleton<IPlanPromptSection, PlanMusicGuideSection>();
        services.AddSingleton<IPlanPromptSection, PlanFormatSection>();
        services.AddSingleton<IVersionFolders, VersionFolders>();
        services.AddSingleton<IVideoWorkLayout, VideoWorkLayout>();
        services.AddSingleton<IPlaceholderImage, PlaceholderImage>();
        services.AddSingleton<IQualityLoop, QualityLoop>();
        services.AddSingleton<IMidiWriter, MidiWriter>();
        services.AddSingleton<IMusicCatalog, MusicCatalog>();
        services.AddSingleton<IMusicMatcher, MusicMatcher>();
        services.AddSingleton<IPromptMemoryBuilder, PromptMemoryBuilder>();
        services.AddSingleton<IAssetLedger, AssetLedger>();
        services.AddSingleton<ITimeNotesStore, TimeNotesStore>();
        services.AddSingleton<IVideoCodePromptSection, CodeGuideSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeRoleSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeContractSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeLookSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeDesignSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeCaptionSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeTransitionSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeSafetySection>();
        services.AddSingleton<IVideoCodePromptSection, CodeSvgSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeTemplateSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeAnswerSection>();
        services.AddSingleton<IVideoCodePromptSection, CodeChecklistSection>();
        services.AddSingleton<IVideoCodeUserSection, CodeUserVideoSection>();
        services.AddSingleton<IVideoCodeUserSection, CodeUserFrameSection>();
        services.AddSingleton<IVideoCodeUserSection, CodeUserLanguageSection>();
        services.AddSingleton<IVideoCodeUserSection, CodeUserLookSection>();
        services.AddSingleton<IVideoCodeUserSection, CodeUserScenesSection>();
        services.AddSingleton<IVideoCodeUserSection, CodeUserEndSection>();
        services.AddSingleton<IVideoCodeRepair, VideoCodeRepair>();
        services.AddSingleton<IChannelSamplePicker, ChannelSamplePicker>();
        services.AddSingleton<ITempoProfileMerger, TempoProfileMerger>();
        services.AddSingleton<IChannelLanguageGuess, ChannelLanguageGuess>();
        services.AddSingleton<IChannelDraftBuilder, ChannelDraftBuilder>();
    }
}
