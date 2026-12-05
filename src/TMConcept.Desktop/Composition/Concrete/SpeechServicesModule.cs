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
/// The voices (0.1.88, big classes 3: was part of DesktopServices.Build): Speech's module, the speech worker, the built-in, Python and
/// online voices, the account voices, the pronunciation and the speech service.
/// </summary>
public sealed class SpeechServicesModule(AppPaths paths) : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        new Speech.Composition.SpeechModule().Register(services); // 0.1.84: voice model installer, Python layout, files, installer, models, worker
        services.AddSingleton(s => new Speech.Speech.SpeechWorkerClient(s.GetRequiredService<Core.Processes.IChildProcessGuard>(),
            s.GetRequiredService<ILogger<Speech.Speech.SpeechWorkerClient>>()) { LogDirectory = paths.LogDirectory, LibraryDirectory = paths.LibraryDirectory });
        services.AddSingleton<Speech.Speech.ISpeechWorkerClient>(s => s.GetRequiredService<Speech.Speech.SpeechWorkerClient>());
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.SupertonicSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.KokoroSpeechEngine>();
        services.AddSingleton<Core.Speech.IVoiceSampleConverter, Engines.Media.FfmpegVoiceSampleConverter>();
        services.AddSingleton<Core.Speech.IVoiceSampleLibrary, Core.Speech.VoiceSampleLibrary>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.PocketSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.ChatterboxSpeechEngine>();

        // The Python voices (0.1.17): uv installs a pinned Python and one environment per voice family into <tools>/speech-py; each voice speaks
        // in one Python worker (one voice at a time), on an NVIDIA card through CUDA when there is one; uv's cache is emptied after each install run (2 Dec).
        services.AddSingleton<Core.Components.IInstallCleanup, Speech.Python.UvCacheCleanup>();
        foreach (var voice in Speech.Python.PythonVoices.All)
        {
            services.AddSingleton<Core.Speech.ISpeechEngine>(s => new Speech.Python.PythonSpeechEngine(voice, s.GetRequiredService<Speech.Python.PythonLayout>(),
                s.GetRequiredService<Speech.Python.PythonInstaller>(), s.GetRequiredService<Speech.Python.PythonModelStore>(),
                s.GetRequiredService<Speech.Python.PythonWorkerClient>(), s.GetRequiredService<Core.Speech.IVoiceSampleLibrary>(),
                s.GetRequiredService<Core.Hardware.IGpuInfo>(), s.GetRequiredService<ILogger<Speech.Python.PythonSpeechEngine>>(),
                s.GetRequiredService<Core.Speech.IWaveFile>()));
        }

        services.AddSingleton<Core.Speech.ISpeechEngine, Speech.Speech.AhenkCepSpeechEngine>();
        services.AddSingleton<Speech.Embeddings.LocalEmbedder>();
        services.AddSingleton<Core.Duplicates.ILocalEmbedder>(s => s.GetRequiredService<Speech.Embeddings.LocalEmbedder>());
        services.AddSingleton<Speech.Embeddings.ILocalEmbedderInstall>(s => s.GetRequiredService<Speech.Embeddings.LocalEmbedder>());
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.OpenAISpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.GeminiSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.GoogleCloudSpeechEngine>();
        services.AddSingleton<Core.Speech.ISpeechEngine, Providers.Speech.ElevenLabsSpeechEngine>();
        // 0.1.47 (C6, H4): the voices of the user's ElevenLabs account, read when a key is saved and when a voice picker shows them.
        services.AddSingleton<Core.Speech.IAccountVoiceSource, Providers.Speech.ElevenLabsVoiceSource>();
        services.AddSingleton<Core.Speech.AccountVoiceLibrary>();
        services.AddSingleton<Core.Speech.IAccountVoiceLibrary>(s => s.GetRequiredService<Core.Speech.AccountVoiceLibrary>());
        // Plan 0.1.96: read again after a key is saved, with every other account list (Core.Keys.AccountListFollowUp).
        services.AddSingleton<Core.Keys.IAccountListLibrary>(s => s.GetRequiredService<Core.Speech.AccountVoiceLibrary>());
        services.AddSingleton<Core.Pronunciation.ISpeechTextNormalizer, Core.Pronunciation.TurkishSpeechTextNormalizer>();
        services.AddSingleton<Core.Pronunciation.IPronunciationService, Core.Pronunciation.PronunciationService>();
        services.AddSingleton<Core.Speech.ISpeechService, Core.Speech.SpeechService>();
    }
}
