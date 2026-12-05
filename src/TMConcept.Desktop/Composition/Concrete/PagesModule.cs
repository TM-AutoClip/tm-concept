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
/// The pages and their parts (0.1.88, big classes 3: was the second half of DesktopServices.AddDesktop): the video page's choice sections, the
/// concept page's parts, the local servers' form, the dialogs, the updates and the two editions, the repository's model catalog, the storage
/// manager, the reports, "Kanaldan esinlen" (0.1.53), the player, the step views, the pages and the settings sections.
/// </summary>
public sealed class PagesModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // S1 (28 Nov 2026): the video page's choices that change the video, one section each (the page and the settings provider share them).
        AddVideoChoice<VideoTemplateChoiceViewModel, VideoTemplateChoiceView>(services);
        AddVideoChoice<VideoLookViewModel, VideoLookView>(services);
        AddVideoChoice<VideoMediaViewModel, VideoMediaView>(services);

        // The concept page's parts: the page (a singleton) gets its own bar, runner, sections and detail panel; status changes: one service.
        services.AddSingleton<Concepts.IConceptActions, Concepts.ConceptActions>();
        services.AddTransient<Concepts.IConceptRunner, Concepts.ConceptRunner>();
        services.AddTransient<ConceptSettingsViewModel>();
        services.AddTransient<TopicSectionViewModel>();
        services.AddTransient<IdeaSectionViewModel>();
        services.AddTransient<DocumentSectionViewModel>();
        services.AddTransient<ResearchSectionViewModel>();
        new PagePartsModule().Register(services); // the library, the detail panel and the other large pages' parts (big classes 2)
        services.AddSingleton<Dialogs.IApiKeyDialog, Dialogs.ApiKeyDialog>();

        // Local servers (package B): the form on Settings → API keys that adds them.
        services.AddSingleton<EndpointEditorViewModel>();
        services.AddSingleton<GoogleSignInViewModel>();
        // Plan 0.1.98: step-by-step guides of the key page (a new guide = one class and one line here), shown one step at a time.
        services.AddSingleton<Guides.IGuideSteps, Guides.GeminiKeyGuide>();
        services.AddSingleton<Guides.IGuideSteps, Guides.GoogleCloudGuide>();
        services.AddSingleton<Guides.IGuideCatalog, Guides.GuideCatalog>();
        services.AddSingleton<Dialogs.IGuideDialog, Dialogs.GuideDialog>();
        // Plan 0.1.97: one "Connect with …" panel per registered key sign-in (Settings → API keys makes them from IEnumerable<IKeySignIn>).
        services.AddSingleton<IKeySignInViewModelFactory, KeySignInViewModelFactory>();
        services.AddSingleton<Dialogs.IConfirmDialog, Dialogs.ConfirmDialog>();
        services.AddSingleton<Dialogs.IInstallDialog, Dialogs.InstallDialog>();
        // Package C (version change): after a new app version the installed components are updated, reinstalled or left for later.
        services.AddSingleton<Dialogs.IUpdateDialog, Dialogs.UpdateDialog>();
        services.AddSingleton(Updates.UpdateTransport.Network);
        services.AddSingleton<Updates.IReleaseFeed, Updates.ReleaseFeed>();
        services.AddSingleton<Updates.ISelfReplacer, Updates.SelfReplacer>();
        services.AddSingleton<Updates.IAppRestarter, Updates.AppRestarter>();
        services.AddSingleton<Updates.IAppUpdater, Updates.AppUpdater>();

        // Two editions (0.1.26): installed by Setup (Velopack; Program.Main registers what Velopack found) or the portable program.
        services.AddSingleton<Updates.IAppEdition>(_ => Updates.VelopackEdition.Current());
        services.AddSingleton<Updates.IInstalledUpdates, Updates.VelopackUpdates>();
        services.AddSingleton<Updates.ISetupLauncher, Updates.SetupLauncher>();
        services.AddSingleton<Updates.IInstalledCopy, Updates.InstalledCopy>();
        services.AddSingleton<Updates.IEditionInstaller, Updates.EditionInstaller>();

        // The repository's model catalog (0.1.26): checked, added at start from the kept copy, read again daily in the background.
        services.AddSingleton<Catalog.IRemoteCatalogReader, Catalog.RemoteCatalogReader>();
        services.AddSingleton<Catalog.IRemoteCatalogUpdater, Catalog.RemoteCatalogUpdater>();
        services.AddSingleton<Dialogs.IAppUpdateDialog, Dialogs.AppUpdateDialog>();
        services.AddSingleton<Dialogs.IWhatsNewDialog, Dialogs.WhatsNewDialog>();
        services.AddSingleton<Components.IComponentReinstaller, Components.ComponentReinstaller>();
        services.AddSingleton<Components.IInstallResume, Components.InstallResume>();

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
        services.AddSingleton<IVersionCheck, VersionCheck>();
        services.AddSingleton<IStartUpdateOffer, StartUpdateOffer>();
        services.AddSingleton<IWhatsNewCheck, WhatsNewCheck>();
        // 0.1.88: former static classes of the storage manager, the log page and the updates.
        services.AddSingleton<DiskSpace.IDiskSelection, DiskSpace.DiskSelection>();
        services.AddSingleton<Logging.IActivityNames, Logging.ActivityNames>();
        services.AddSingleton<Updates.IWhatsNewRange, Updates.WhatsNewRange>();
        services.AddSingleton<Updates.IBundledReleaseNotes, Updates.BundledReleaseNotes>();
        services.AddSingleton<Updates.IReleaseNotes, Updates.ReleaseNotes>();

        services.AddSingleton<Reports.ISystemReport, Reports.SystemReport>();
        services.AddSingleton<Reports.IReportNames, Reports.ReportNames>();
        services.AddSingleton<Reports.IProblemReport, Reports.ProblemReport>();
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
        services.AddSingleton<Videos.IVideoRows, Videos.VideoRows>();
        services.AddSingleton<Videos.IVideoFiles, Videos.VideoFiles>();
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
        services.AddSingleton<Videos.IVideoStepView, Videos.CoverStepView>();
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
        services.AddTransient<IChannelInspirationServices, ChannelInspirationServices>();
        services.AddTransient<ChannelInspirationViewModel>();
        services.AddSingleton<Func<ChannelInspirationViewModel>>(s => () => s.GetRequiredService<ChannelInspirationViewModel>());
        services.AddSingleton<Dialogs.IChannelInspirationDialog, Dialogs.ChannelInspirationDialog>();
    }

    /// <summary>Registers a page (a tab of the main window) and its view.</summary>
    private static void AddPage<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage, TView>(IServiceCollection services)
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
    private static void AddVideoChoice<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSection, TView>(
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
    private static void AddSection<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSection, TView>(
        IServiceCollection services)
        where TSection : SettingsSectionBase
        where TView : Avalonia.Controls.Control, new()
    {
        services.AddSingleton<TSection>();
        services.AddSingleton<SettingsSectionBase>(s => s.GetRequiredService<TSection>());
        services.AddSingleton<IViewRegistration>(new ViewRegistration<TSection, TView>(cache: true));
    }
}
