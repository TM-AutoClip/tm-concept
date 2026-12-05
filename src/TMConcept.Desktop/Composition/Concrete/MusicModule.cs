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
/// The music (0.1.88, big classes 3: was part of DesktopServices.Build): the ready library, the analysis and the Openverse search (0.1.45),
/// generated music (local families and online models, 0.1.46 and 28 Nov 2026), the app's own composer (0.1.55), "Müziklerim" (0.1.54) and one
/// handler per music source (S2).
/// </summary>
public sealed class MusicModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // 0.1.45 (C4, F7, F8, S6): the ready music library (a component, downloaded after a confirmation), the music analysis with the app's
        // ffmpeg and the Openverse audio search (no key; only when the user searches).
        services.AddSingleton<Core.Music.MusicLibraryStore>();
        services.AddSingleton<Core.Music.IMusicLibrary>(s => s.GetRequiredService<Core.Music.MusicLibraryStore>());
        services.AddSingleton<Core.Music.IMusicLibraryInstall>(s => s.GetRequiredService<Core.Music.MusicLibraryStore>());
        services.AddSingleton<Core.Music.IMusicFileUsage, Core.Music.MusicFileUsage>();
        services.AddSingleton<Core.Components.IComponentSource, Core.Music.MusicLibraryComponentSource>();
        services.AddSingleton<Core.Music.IMusicAudio, Engines.Media.FfmpegMusicAudio>();
        services.AddSingleton<Core.Music.IMusicSearch, Providers.Music.OpenverseAudioClient>();
        // 0.1.46 (C5): generated music — the local ACE-Step 1.5 through rakkase (two components, installed only after a yes) and the online
        // Lyria / ElevenLabs Music models.
        services.AddSingleton<Speech.Music.RakkaseLayout>();
        services.AddSingleton<Speech.Music.RakkaseInstaller>();
        services.AddSingleton<Speech.Music.IRakkaseInstaller>(s => s.GetRequiredService<Speech.Music.RakkaseInstaller>());
        services.AddSingleton<Core.Components.IComponentSource, Speech.Music.MusicComponentSource>();
        services.AddSingleton<ILocalModelSource, Speech.Music.MusicModelSource>();
        services.AddSingleton<Core.Music.IAudioGenerator, Speech.Music.RakkaseMusicGenerator>();
        // 28 Nov 2026: the MusicGen, MAGNeT, AudioLDM 2, DiffRhythm, SongGeneration and YuE families (most with non-commercial weights: the orange warning and a one-time question;
        // each family its own Python environment, each model its own weights component, all installed only after a yes).
        services.AddSingleton<Speech.Music.LocalMusicLayout>();
        services.AddSingleton<Speech.Music.ILocalMusicLayout>(s => s.GetRequiredService<Speech.Music.LocalMusicLayout>());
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
        // Music 1 (2 Dec 2026): the asked length planned from the model's abilities and made in pieces joined by a cross-fade; the models'
        // setting values saved per model (EF Core, music_model_settings).
        services.AddSingleton<Core.Music.IMusicLengthPlanner, Core.Music.MusicLengthPlanner>();
        // Music 5: the join, the level and the cleaning run ffmpeg through one step that names its failures.
        services.AddSingleton<Engines.Media.IMusicFfmpeg, Engines.Media.MusicFfmpeg>();
        services.AddSingleton<Core.Music.IMusicJoiner, Engines.Media.FfmpegMusicJoiner>();
        services.AddSingleton<Core.Music.IMusicPieceSet, Core.Music.MusicPieceSet>();
        // Music 5 (3 Dec 2026): every made piece levelled once (measured loudness, one gain under a true-peak ceiling, 48 kHz, 24-bit FLAC), and
        // "Sesi temizle" in Müziklerim: ffmpeg's FFT denoiser and noisereduce (an optional component, installed only after a yes); a new
        // cleaner is a new IMusicCleaner registration.
        services.AddSingleton<Core.Music.IMusicGain, Core.Music.MusicGain>();
        services.AddSingleton<Core.Music.IMusicLevel, Engines.Media.FfmpegMusicLevel>();
        services.AddSingleton<Core.Music.IMusicCleanFiles, Engines.Media.FfmpegCleanFiles>();
        services.AddSingleton<Core.Music.IMusicCleaner, Engines.Media.FfmpegHissCleaner>();
        services.AddSingleton<Core.Music.IMusicCleaner, Speech.Music.NoiseReduceCleaner>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Music.SoundCleanComponentSource>();
        services.AddSingleton<Core.Music.IMusicCleaning, Core.Music.MusicCleaning>();
        services.AddSingleton<Core.Music.IMusicModelSettings, Core.Music.MusicModelSettings>();
        // Music 2 (3 Dec 2026): the prompt form's choices, the reader of the written words (their tags) and the "translate to English" call.
        services.AddSingleton<Core.Music.IMusicPromptVocabulary, Core.Music.MusicPromptVocabulary>();
        services.AddSingleton<Core.Music.IMusicLyricsReader, Core.Music.MusicLyricsReader>();
        services.AddSingleton<Core.Music.IMusicPromptTranslator, Core.Music.MusicPromptTranslator>();
        services.AddSingleton<Core.Music.IMusicProducer, Core.Music.MusicProducer>();
        services.AddSingleton<Core.Music.IMusicFileCopier, Core.Music.MusicFileCopier>();
        // Music 4 (3 Dec 2026): the chosen music model's guide for the video's coding model (from the model's own data) and the piece it may
        // ask in the app's words; made when generated music is prepared.
        services.AddSingleton<Core.Music.IMusicModelGuide, Core.Music.MusicModelGuide>();
        services.AddSingleton<Core.Music.IMusicPieceFormat, Core.Music.MusicPieceFormat>();
        services.AddSingleton<Core.Music.IVideoMusicGuides, Core.Music.VideoMusicGuides>();

        // S2 (28 Nov 2026): one handler per music source; the form, the checks, the estimate and the music step ask the catalog for the one of a source.
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.OffMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.MyMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.LibraryMusicSource>();
        // Music 3 (3 Dec 2026): generated music is one source, its model from the one list of the music page.
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.GeneratedMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceHandler, Core.Music.OwnFileMusicSource>();
        services.AddSingleton<Core.Music.IMusicSourceCatalog, Core.Music.MusicSourceCatalog>();
        // Music 3: a piece is asked the same way on the music page and for a video (the shared composer); a video's piece is asked with the
        // profile's form and the scene plan's hints, and kept in Müziklerim named after its video.
        services.AddSingleton<Core.Music.IMusicRequestComposer, Core.Music.MusicRequestComposer>();
        services.AddSingleton<Core.Music.IVideoMusicBrief, Core.Music.VideoMusicBrief>();
        services.AddSingleton<Core.Music.IVideoMusicKeeper, Core.Music.VideoMusicKeeper>();
        services.AddSingleton<Core.Music.IMusicMaker, Core.Music.MusicMaker>();
        services.AddSingleton<Core.Videos.IVideoMusicStep, Core.Videos.VideoMusicStep>();
    }

    /// <summary>Registers a local music family's generator (S8): one instance, both the sound generator of its models and the family the components are
    /// made for, so a family is offered exactly when its generator is registered.</summary>
    private static void AddLocalMusicFamily<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TGenerator>(
        IServiceCollection services)
        where TGenerator : class, Core.Music.IAudioGenerator, Speech.Music.ILocalMusicFamilyGenerator
    {
        services.AddSingleton<TGenerator>();
        services.AddSingleton<Core.Music.IAudioGenerator>(s => s.GetRequiredService<TGenerator>());
        services.AddSingleton<Speech.Music.ILocalMusicFamilyGenerator>(s => s.GetRequiredService<TGenerator>());
    }
}
