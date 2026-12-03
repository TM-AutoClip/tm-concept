using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Tests.Engines;
using TMConcept.Core.Paths;

namespace TMConcept.Tests;

/// <summary>
/// The app's music source handlers (S2, 28 Nov 2026) over the services a test gives: the same five classes and order as the app's DI (music 3:
/// one generated source). Without a service the handlers get one that has nothing (no music model, no library, an empty "Müziklerim");
/// without media tools a file is never copied (the checks and the estimate never copy).
/// </summary>
internal static class MusicSourcesFor
{
    /// <summary>The catalog of the sources over these services.</summary>
    public static IMusicSourceCatalog Of(IMusicGenerators? generators = null, IMusicLibrary? library = null, IMediaTools? media = null,
        IMusicPieceRunner? pieces = null, IMyMusic? mine = null)
    {
        var models = generators ?? new NoGenerators();
        var producer = Producer(models, pieces);
        var copier = new MusicFileCopier(media!, NullLogger<MusicFileCopier>.Instance, new FileCopier());
        return new MusicSourceCatalog(
        [
            new OffMusicSource(),
            new MyMusicSource(copier, new MusicAssetEntries(), mine ?? new Fakes.FakeMyMusic(), NullLogger<MyMusicSource>.Instance),
            new LibraryMusicSource(library ?? new NoLibrary(), copier, new MusicAssetEntries(), NullLogger<LibraryMusicSource>.Instance),
            new GeneratedMusicSource(models, producer, Guides(producer), NullLogger<GeneratedMusicSource>.Instance),
            new OwnFileMusicSource(copier, new MusicAssetEntries()),
        ]);
    }

    /// <summary>
    /// The producer over these services (the real piece runner unless one is given; music 1: the real length planner and piece set, pieces
    /// joined by a fake joiner, their lengths read by <paramref name="lengths"/> or none, the settings kept in memory; music 5: levelled by
    /// <paramref name="level"/>, else by a fake that hands the piece back as it is).
    /// </summary>
    public static IMusicProducer Producer(IMusicGenerators generators, IMusicPieceRunner? pieces = null, IMediaTools? lengths = null,
        IMusicJoiner? joiner = null, IMusicSettingRows? settings = null, IMusicLevel? level = null) =>
        new MusicProducer(generators, new MusicLengthPlanner(),
            new MusicPieceSet(pieces ?? new MusicPieceRunner(new ImageBackendTests.FakeCoordinator(), NullLogger<MusicPieceRunner>.Instance),
                joiner ?? new Fakes.FakeMusicJoiner(), lengths ?? new Fakes.FakePieceLengths(), NullLogger<MusicPieceSet>.Instance),
            new MusicModelSettings(settings ?? new Fakes.FakeMusicSettingRows()), level ?? new Fakes.FakeMusicLevel());

    /// <summary>
    /// The guides of a video's generated music (music 4) over <paramref name="producer"/>: the real guide writer and piece format, the settings
    /// kept in <paramref name="settings"/> (in memory when not given).
    /// </summary>
    public static IVideoMusicGuides Guides(IMusicProducer producer, IMusicSettingRows? settings = null) =>
        new VideoMusicGuides(producer, new MusicModelSettings(settings ?? new Fakes.FakeMusicSettingRows()), Styled.MusicGuides, Styled.MusicPieces);

    /// <summary>No music model.</summary>
    private sealed class NoGenerators : IMusicGenerators
    {
        public IReadOnlyList<CatalogModel> Models => [];

        public CatalogModel? Find(string generator) => null;

        public bool Ready(CatalogModel model) => false;

        public Task<ResolvedModel> ResolveAsync(CatalogModel model, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("No music model in these tests.");

        public IAudioGenerator? For(CatalogModel model) => null;
    }

    /// <summary>No library installed.</summary>
    private sealed class NoLibrary : IMusicLibrary
    {
        public IReadOnlyList<MusicTrack> Tracks => [];

        public string Folder => string.Empty;

        public string PickedFolder => string.Empty;

        public bool Ready => false;

        public string? FileOf(MusicTrack track) => null;
    }
}
