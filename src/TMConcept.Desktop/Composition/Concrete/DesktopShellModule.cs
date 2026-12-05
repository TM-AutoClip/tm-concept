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
/// The desktop app's own services (0.1.88, big classes 3: was the first half of DesktopServices.AddDesktop): the session, the concept
/// services, the shell, the dialogs, the activity log, the spending, the notifier, the start, the model pickers and the video page's parts, the
/// model fits and the music forms.
/// </summary>
public sealed class DesktopShellModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IAppSession, AppSession>();
        services.AddSingleton<ICurrentProfile>(s => s.GetRequiredService<IAppSession>());
        services.AddSingleton<ISettingsAccess>(s => s.GetRequiredService<IAppSession>());
        services.AddSingleton<IConceptEvents, ConceptEvents>();
        services.AddSingleton<Core.Concepts.IConceptGenerator, Core.Concepts.ConceptGenerator>();
        // 0.1.88 (big classes 3): the concept generator's parts, and the prompt files behind four small contracts (one instance).
        services.AddSingleton<Core.Concepts.ConceptPromptBuilder>();
        services.AddSingleton<Core.Concepts.IConceptPrompts>(s => s.GetRequiredService<Core.Concepts.ConceptPromptBuilder>());
        services.AddSingleton<Core.Concepts.IDocumentTopicPrompts>(s => s.GetRequiredService<Core.Concepts.ConceptPromptBuilder>());
        services.AddSingleton<Core.Concepts.IEditPrompts>(s => s.GetRequiredService<Core.Concepts.ConceptPromptBuilder>());
        services.AddSingleton<Core.Concepts.ITopicPrompts>(s => s.GetRequiredService<Core.Concepts.ConceptPromptBuilder>());
        services.AddSingleton<Core.Concepts.IConceptRunCharge, Core.Concepts.ConceptRunCharge>();
        services.AddSingleton<Core.Concepts.IConceptBatchPrompt, Core.Concepts.ConceptBatchPrompt>();
        services.AddSingleton<Core.Concepts.IConceptRunPlanner, Core.Concepts.ConceptRunPlanner>();
        services.AddSingleton<Core.Concepts.IConceptBatchCall, Core.Concepts.ConceptBatchCall>();
        services.AddSingleton<Core.Concepts.IConceptSceneRepair, Core.Concepts.ConceptSceneRepair>();
        services.AddSingleton<Core.Concepts.IConceptDuplicateSift, Core.Concepts.ConceptDuplicateSift>();
        services.AddSingleton<Core.Concepts.IFocusSource, Core.Concepts.EmbeddedFocusSource>();
        services.AddSingleton<Core.Concepts.ITopicSuggester, Core.Concepts.TopicSuggester>();
        services.AddSingleton<Core.Concepts.IConceptEditor, Core.Concepts.ConceptEditor>();
        services.AddSingleton<ShellLauncher>();
        services.AddSingleton<IShellLauncher>(s => s.GetRequiredService<ShellLauncher>());
        services.AddSingleton<IWindowHost, WindowHost>();
        services.AddSingleton<IFileDialogs, FileDialogs>();
        services.AddSingleton<ActivityLog>();
        services.AddSingleton<IActivityLog>(s => s.GetRequiredService<ActivityLog>());
        services.AddSingleton<IActivityFeed>(s => s.GetRequiredService<ActivityLog>());
        services.AddSingleton<Work.IWorkStatus, Work.WorkStatus>();
        services.AddSingleton<Work.ISpendingReport, Work.SpendingReport>();
        services.AddSingleton<Work.ISpendingMeter, Work.SpendingMeter>();
        services.AddSingleton<IPriceInfo, PriceInfo>();
        services.AddSingleton<ToastNotifier>();
        services.AddSingleton<INotifier>(s => s.GetRequiredService<ToastNotifier>());
        services.AddSingleton<IAppStartup, AppStartup>();
        services.AddSingleton<ITaskbarIcon, TaskbarIcon>(); // 0.1.88: was a static class
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<Diagnostics.IFrameProbe, Diagnostics.DispatcherFrameProbe>();
        services.AddTransient<FirstRunViewModel>();
        services.AddTransient<UnlockViewModel>();

        // The one order of every model list (0.1.60): what runs here, online, red last.
        services.AddSingleton<IModelListOrder, ModelListOrder>();
        new ModelPickerModule().Register(services); // one model picker per page that uses models, and its parts (0.1.88, big classes 1)
        new VideoPageModule().Register(services); // the video page's parts (0.1.88, big classes 1)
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
        services.AddSingleton<Catalog.IModelFactLookup, Catalog.ModelFactLookup>(); // 0.1.88: was a static class
        services.AddSingleton<Core.Pipeline.IVideoStepSet, Core.Pipeline.VideoStepSet>();
        services.AddSingleton<Core.Covers.ICoverSwitch, Videos.CoverSwitch>(); // plan 0.1.94: "Kapak da üret", read by every video as it starts
        // S3 (B8): the music forms' parts (the model choice shared by the music page and the video page, the library, the reference video).
        services.AddSingleton<Music.IMusicChoiceText, Music.MusicChoiceText>();
        services.AddSingleton<Music.IMusicModelList, Music.MusicModelList>();
        // Music 1 (2 Dec 2026): the chosen music model's settings panel builds its rows from the settings' declarations.
        services.AddSingleton<Music.IMusicSettingRowMaker, Music.MusicSettingRowMaker>();
        services.AddSingleton<Dialogs.IFilePicker, Dialogs.FilePicker>();
        services.AddSingleton<Components.MediaToolInstaller>();
        services.AddSingleton<Components.IMusicLibraryInstaller>(s => s.GetRequiredService<Components.MediaToolInstaller>());
        services.AddSingleton<Components.IReferenceToolsInstaller>(s => s.GetRequiredService<Components.MediaToolInstaller>());
        services.AddSingleton<IMusicFormFactory, MusicFormFactory>();
        services.AddSingleton<IMusicProgressText, MusicProgressText>();
        // Music 3 (3 Dec 2026): the searchable drop-down lists (the video page's "Müziklerim" first) and what a row of "Müziklerim" can do
        // besides listen, delete and clean (a new name, its video, an edit outside the app put back).
        services.AddSingleton<Search.ISearchMatcher, Search.SearchMatcher>();
        services.AddSingleton<Search.ISearchPickers, Search.SearchPickers>();
        services.AddSingleton<Music.IMyMusicEditor, Music.MyMusicEditor>();
    }
}
