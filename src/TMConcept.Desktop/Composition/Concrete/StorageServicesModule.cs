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
/// The data of the app (0.1.88, big classes 3: was DesktopServices.AddStorage): the database key and the master password, the operating
/// system's own services, Storage's module and every store.
/// </summary>
public sealed class StorageServicesModule(IOsModule os) : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<DatabaseKey>();
        services.AddSingleton<IDatabaseKey>(s => s.GetRequiredService<DatabaseKey>());
        services.AddSingleton(KdfParameters.Default);
        services.AddSingleton<UiMasterPassword>();
        services.AddSingleton<IMasterPasswordSource>(s => s.GetRequiredService<UiMasterPassword>());
        services.AddSingleton<IMasterPasswordEntry>(s => s.GetRequiredService<UiMasterPassword>());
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
        services.AddSingleton<Core.Music.IMusicSettingRows, MusicSettingRows>();
        services.AddSingleton<Core.Profiles.IProfileChoiceStore<Core.Styles.TemplateChoice>, Core.Styles.TemplateChoiceStore>();
        services.AddSingleton<Core.Profiles.IProfileChoiceStore<Core.Styles.VideoLook>, Core.Styles.VideoLookStore>();
        services.AddSingleton<Core.Profiles.IProfileChoiceStore<Core.Styles.VideoMedia>, Core.Styles.VideoMediaStore>();
        services.AddSingleton<Core.Styles.IVideoPaletteStore, VideoPaletteStore>();
        services.AddSingleton<Core.Music.IMusicFormStore, MusicFormStore>(); // music 2: the Müzik üret page's last form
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
        // The lists read from an account: one store per kind (voices 0.1.47, models plan 0.1.96) over one shared base.
        services.AddSingleton<Core.Speech.IAccountVoiceCache, AccountVoiceCache>();
        services.AddSingleton<Core.Models.IAccountModelCache, AccountModelCache>();
    }
}
