using Shouldly;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Tests.Fakes;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Core;

/// <summary>
/// Music 5 (3 Dec 2026): the producer the music page and the video share levels what it made exactly once — one piece or the joined pieces —
/// in the request's own folder, and a paid piece whose level fails keeps its price in the failure (it was billed). Fake generators, joiner
/// and level: no model, no ffmpeg.
/// </summary>
public sealed class MusicLevelFlowTests : IDisposable
{
    private static readonly CatalogModel Local = new()
    {
        Provider = ModelProviders.Local, Id = "fake-music", Name = "Fake music", Capabilities = ModelCapability.Music,
    };

    private static readonly CatalogModel Clip = new()
    {
        Provider = "google", Id = "lyria-3-clip-preview", Name = "Lyria 3 Clip", Capabilities = ModelCapability.Music, MusicUsdPerPiece = 0.04m, MusicSeconds = 30,
    };

    private readonly TempPaths _paths = new();

    public void Dispose() => _paths.Dispose();

    [Fact]
    public async Task OnePieceIsLevelledOnceInItsFolder()
    {
        var level = new FakeMusicLevel();
        var generator = new FakeLengthGenerator(Local);
        var request = Request(Local, 30);

        var made = await MusicSourcesFor.Producer(new FakeOneGenerator(generator), level: level).ProduceAsync(request, CancellationToken.None);

        var levelled = level.Levelled.ShouldHaveSingleItem();
        levelled.Folder.ShouldBe(request.OutputFolder);
        levelled.Music.File.ShouldBe(Path.Combine(request.OutputFolder, "piece.wav"), "the model's own piece, as it made it");
        made.ShouldBe(levelled.Music, "what the level hands back is what the page and the video get");
    }

    [Fact]
    public async Task JoinedPiecesAreLevelledOnceAfterTheJoinNotPieceByPiece()
    {
        var level = new FakeMusicLevel();
        var joiner = new FakeMusicJoiner();
        var generator = new FakeLengthGenerator(Local)
        {
            Abilities = new MusicAbilities(20, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly),
        };
        var lengths = new FakePieceLengths(generator.LengthOf);
        var request = Request(Local, 60);

        await MusicSourcesFor.Producer(new FakeOneGenerator(generator), lengths: lengths, joiner: joiner, level: level).ProduceAsync(request, CancellationToken.None);

        generator.Requests.Count.ShouldBe(4);
        joiner.Joins.ShouldHaveSingleItem();
        level.Levelled.ShouldHaveSingleItem().Music.File.ShouldBe(Path.Combine(request.OutputFolder, MusicPieceSet.JoinedName), "one level, of the joined piece");
    }

    [Fact]
    public async Task APaidPieceWhoseLevelFailsKeepsItsPriceInTheFailure()
    {
        var level = new FakeMusicLevel { Fail = true };
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(new FakeLengthGenerator(Clip)), level: level);

        var error = await Should.ThrowAsync<MusicGenerationException>(() => producer.ProduceAsync(Request(Clip, 30), CancellationToken.None));

        error.ChargedUsd.ShouldBe(0.04m, "the clip was billed before the level failed");
        error.ChargedExact.ShouldBeTrue();
        level.Levelled.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AFreePieceWhoseLevelFailsIsANamedFailureWithoutAPrice()
    {
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(new FakeLengthGenerator(Local)), level: new FakeMusicLevel { Fail = true });

        var error = await Should.ThrowAsync<MusicGenerationException>(() => producer.ProduceAsync(Request(Local, 30), CancellationToken.None));

        error.ChargedUsd.ShouldBe(0);
        error.Code.ShouldBe(MusicFailure.Music);
    }

    private MusicGenerationRequest Request(CatalogModel model, int seconds) =>
        new(new ResolvedModel(model, new ApiKey { Provider = model.Provider, Secret = "key" }, string.Empty), "calm strings", seconds, null, true,
            Path.Combine(_paths.WorkDirectory, "m-" + Guid.NewGuid().ToString("N")), MusicGenerationRules.DefaultSeed);
}
