using Shouldly;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Tests.Fakes;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Core;

/// <summary>
/// Music 1 (2 Dec 2026, the developer: "60 sn seçiliyken 20 sn üretip bırakıyor … video hattı 60 sn beklerken 20 sn almamalı"): the asked
/// length is planned from the model's abilities (one piece, or pieces of at most its longest joined by a cross-fade), made piece by piece with
/// its own seed and folder, measured, filled up by a free model that made less, never by a paid one, and joined to exactly the asked length;
/// the estimate adds up the planned pieces; the model's saved settings go with a request that carries none. Fake generators, lengths and
/// joiner: no model, no ffmpeg, no network.
/// </summary>
public sealed class MusicLengthTests : IDisposable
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

    [Theory]
    [InlineData(20, 60, 4, 17)]
    [InlineData(30, 60, 3, 22)]
    [InlineData(10, 60, 8, 10)]
    [InlineData(600, 60, 1, 60)]
    [InlineData(20, 20, 1, 20)]
    public void ALengthLongerThanTheModelMakesIsJoinedFromEqualPieces(int longest, int asked, int pieces, int each)
    {
        var plan = new MusicLengthPlanner().Plan(new MusicAbilities(longest, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.AnyLanguage), asked, sung: false);

        plan.Seconds.ShouldBe(asked);
        plan.Pieces.Count.ShouldBe(pieces);
        plan.Pieces.ShouldAllBe(p => p == each);
        plan.Pieces.ShouldAllBe(p => p <= longest, "no piece asks more than the model makes at once");
        ((plan.Pieces.Count * each) - ((plan.Pieces.Count - 1) * plan.CrossfadeSeconds)).ShouldBeGreaterThanOrEqualTo(asked, "the joined pieces reach the length");
        plan.Joins.ShouldBeTrue();
    }

    [Fact]
    public void WordsAreNeverSungTwiceAndAWholePaidSongIsNotJoined()
    {
        var planner = new MusicLengthPlanner();
        var singer = new MusicAbilities(60, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly) { Lyrics = true };
        var song = new MusicAbilities(120, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.AnyLanguage) { JoinsPieces = false };

        var sung = planner.Plan(singer, 180, sung: true);
        sung.Pieces.ShouldBe([60]);
        sung.Joins.ShouldBeFalse("a sung piece is one piece; the video loops it");
        sung.Seconds.ShouldBe(60);
        planner.Plan(singer, 180, sung: false).Pieces.Count.ShouldBe(4, "the same model joins instrumental pieces");
        var whole = planner.Plan(song, 300, sung: false);
        whole.Pieces.ShouldBe([120]);
        whole.Joins.ShouldBeFalse();
        planner.Plan(song, 5, sung: false).Seconds.ShouldBe(MusicGenerationRules.MinSeconds, "the shortest asked length");
    }

    [Fact]
    public void AVeryShortPieceStopsAtTheMostPiecesAndTheVideoLoopsTheRest()
    {
        var plan = new MusicLengthPlanner().Plan(new MusicAbilities(10, 10, MusicLengthKind.Fixed, MusicAbilities.EnglishOnly), MusicGenerationRules.MaxSeconds, sung: false);

        plan.Pieces.Count.ShouldBe(MusicGenerationRules.MaxPieces);
        plan.Seconds.ShouldBeLessThan(MusicGenerationRules.MaxSeconds);
        plan.Seconds.ShouldBe((int)((MusicGenerationRules.MaxPieces * 10) - ((MusicGenerationRules.MaxPieces - 1) * plan.CrossfadeSeconds)));
    }

    [Fact]
    public async Task SixtySecondsOfATwentySecondModelAreFourPiecesJoinedToExactlySixty()
    {
        // The developer's case: AudioLDM 2 Large (20 s at once) made 20 s of the 60 s asked; now four pieces of 17 s joined by 2 s cross-fades.
        var generator = new FakeLengthGenerator(Local) { Abilities = new MusicAbilities(20, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly) };
        var joiner = new FakeMusicJoiner();
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(generator), lengths: new FakePieceLengths(generator.LengthOf), joiner: joiner);
        var seen = new List<MusicProgress>();
        var request = Request(Local, 60) with { Progress = new FakeSyncProgress(seen.Add) };

        var made = await producer.ProduceAsync(request, CancellationToken.None);

        generator.Requests.Select(r => r.Seconds).ShouldBe([17, 17, 17, 17]);
        generator.Requests.Select(r => r.Seed).ShouldBe([1987, 1988, 1989, 1990], "each piece its own seed, the same request the same pieces");
        generator.Requests.Select(r => r.OutputFolder).Distinct().Count().ShouldBe(4, "each piece its own folder");
        var join = joiner.Joins.ShouldHaveSingleItem();
        join.Files.Count.ShouldBe(4);
        join.Crossfade.ShouldBe(MusicGenerationRules.CrossfadeSeconds);
        join.Seconds.ShouldBe(60, "exactly the asked length");
        made.File.ShouldEndWith(MusicPieceSet.JoinedName);
        made.Usd.ShouldBe(0);
        seen.Where(p => p.Pieced).Select(p => (p.Piece, p.Pieces)).Distinct().ShouldBe([(1, 4), (2, 4), (3, 4), (4, 4)], "the bar says which piece");
    }

    [Fact]
    public async Task APieceTheModelMakesAtOnceIsKeptAsItWasMade()
    {
        var generator = new FakeLengthGenerator(Local);
        var joiner = new FakeMusicJoiner();
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(generator), lengths: new FakePieceLengths(generator.LengthOf), joiner: joiner);

        var made = await producer.ProduceAsync(Request(Local, 60), CancellationToken.None);

        generator.Requests.ShouldHaveSingleItem().Seconds.ShouldBe(60, "the length goes to the model");
        joiner.Joins.ShouldBeEmpty();
        made.File.ShouldEndWith("piece.wav");
    }

    [Fact]
    public async Task AFreeModelThatMadeLessThanAskedMakesAnotherPieceAndAPaidOneDoesNot()
    {
        // A song model chooses its own length: 40 s of the 60 s asked.
        var free = new FakeLengthGenerator(Local) { MadeSeconds = 40, Abilities = new MusicAbilities(150, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly) };
        var joiner = new FakeMusicJoiner();
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(free), lengths: new FakePieceLengths(free.LengthOf), joiner: joiner);

        await producer.ProduceAsync(Request(Local, 60), CancellationToken.None);

        free.Requests.Select(r => r.Seconds).ShouldBe([60, 22], "the second piece asks what is missing plus the cross-fade");
        joiner.Joins.ShouldHaveSingleItem().Seconds.ShouldBe(60);

        var paid = new FakeLengthGenerator(Clip) { MadeSeconds = 20 };
        var paidJoiner = new FakeMusicJoiner();
        var paidProducer = MusicSourcesFor.Producer(new FakeOneGenerator(paid), lengths: new FakePieceLengths(paid.LengthOf), joiner: paidJoiner);

        var clip = await paidProducer.ProduceAsync(Request(Clip, 30), CancellationToken.None);

        paid.Requests.Count.ShouldBe(1, "no request beyond the price shown before the start");
        paidJoiner.Joins.ShouldBeEmpty();
        clip.Usd.ShouldBe(0.04m);
    }

    [Fact]
    public async Task APaidLengthIsPricedAndMadeAsItsPlannedPieces()
    {
        var clip = new FakeLengthGenerator(Clip) { MadeSeconds = 30, Abilities = new MusicAbilities(30, 30, MusicLengthKind.Fixed, MusicAbilities.AnyLanguage) };
        var joiner = new FakeMusicJoiner();
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(clip), lengths: new FakePieceLengths(clip.LengthOf), joiner: joiner);

        var estimate = producer.Estimate(Clip, 60, sung: false);
        var made = await producer.ProduceAsync(Request(Clip, estimate.Seconds), CancellationToken.None);

        estimate.Seconds.ShouldBe(60);
        estimate.Pieces.ShouldBe(3);
        estimate.Usd.ShouldBe(0.12m, "three clips of 30 s at $0.04 reach 60 s with two cross-fades");
        estimate.Exact.ShouldBeTrue();
        clip.Requests.Count.ShouldBe(3);
        made.Usd.ShouldBe(0.12m);
        joiner.Joins.ShouldHaveSingleItem().Seconds.ShouldBe(60);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(0, 3)]
    public async Task APaidPieceMadeBeforeAFailureIsCarriedByTheFailure(int failAt, int billed)
    {
        // Review of music 1: three clips are billed one by one; a later clip's failure (2) or a failed join (0) still carries what was billed.
        var clip = new FakeLengthGenerator(Clip) { FailAt = failAt };
        var joiner = new FakeMusicJoiner { Fail = failAt == 0 };
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(clip), lengths: new FakePieceLengths(clip.LengthOf), joiner: joiner);

        var error = await Should.ThrowAsync<MusicGenerationException>(() => producer.ProduceAsync(Request(Clip, 60), CancellationToken.None));

        error.ChargedUsd.ShouldBe(billed * 0.04m, $"{billed} clips were made and billed");
        error.ChargedExact.ShouldBeTrue("a clip's price is exact");
        error.Code.ShouldBe(failAt == 0 ? MusicFailure.Music : MusicFailure.Process, "the failure keeps its kind");
        error.InnerException.ShouldBeOfType<MusicGenerationException>();
    }

    [Fact]
    public async Task AFirstPieceThatFailsCarriesNothingAndAPieceTooShortToJoinIsBilled()
    {
        var first = new FakeLengthGenerator(Clip) { FailAt = 1 };
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(first), lengths: new FakePieceLengths(first.LengthOf));
        (await Should.ThrowAsync<MusicGenerationException>(() => producer.ProduceAsync(Request(Clip, 60), CancellationToken.None))).ChargedUsd
            .ShouldBe(0, "nothing was made, nothing billed");

        // Every clip reads as 1 s: the second one is too short to join, and both were billed.
        var tiny = new FakeLengthGenerator(Clip) { MadeSeconds = 1 };
        var tinyProducer = MusicSourcesFor.Producer(new FakeOneGenerator(tiny), lengths: new FakePieceLengths(tiny.LengthOf));
        var error = await Should.ThrowAsync<MusicGenerationException>(() => tinyProducer.ProduceAsync(Request(Clip, 60), CancellationToken.None));
        error.Code.ShouldBe(MusicFailure.Empty);
        error.ChargedUsd.ShouldBe(0.08m);
    }

    [Fact]
    public void WrittenWordsArePlannedAsOnePieceInTheEstimateToo()
    {
        // Review of music 1: the estimate planned without the words and promised two pieces that a sung piece never makes.
        var song = new FakeLengthGenerator(Local)
        {
            Abilities = new MusicAbilities(150, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly) { Lyrics = true },
        };
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(song));

        var plain = producer.Estimate(Local, 300, sung: false);
        var sung = producer.Estimate(Local, 300, sung: true);

        (plain.Seconds, plain.Pieces).ShouldBe((300, 3));
        (sung.Seconds, sung.Pieces).ShouldBe((150, 1), "sung once: one piece, a longer video loops it");
    }

    [Fact]
    public void OnePieceOfAFreeModelThatJoinsIsMeasuredAndAPaidOneIsNot()
    {
        // Review of music 1: a free model's single piece is measured and gets another one when short; a paid one never (the piece set's
        // behaviour, measured in the tests above). Music 5: the estimate no longer says whether ffmpeg is needed: the music page asks for it
        // with every piece (it levels the piece; MusicSettingsPanelTests), so the estimate gives the planned pieces only.
        var own = new FakeLengthGenerator(Local)
        {
            Abilities = new MusicAbilities(150, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly),
        };
        MusicSourcesFor.Producer(new FakeOneGenerator(own)).Estimate(Local, 60, sung: false)
            .ShouldBe(new MusicEstimate(60, 0, true) { Pieces = 1 });

        var clip = new FakeLengthGenerator(Clip);
        var paid = MusicSourcesFor.Producer(new FakeOneGenerator(clip));
        paid.Estimate(Clip, 30, sung: false).Pieces.ShouldBe(1, "one paid clip");
        paid.Estimate(Clip, 60, sung: false).Pieces.ShouldBe(3, "three paid clips are joined");
    }

    [Fact]
    public async Task ARequestWithoutSettingsGetsTheModelsSavedValuesAndOneWithThemKeepsThem()
    {
        var generator = new FakeLengthGenerator(Local) { Declare = m => m.AddNumber("steps", 10, 200, 5, 0, 50) };
        var rows = new FakeMusicSettingRows();
        rows.Saved[ModelBase.KeyOf(Local)] = new Dictionary<string, string> { ["steps"] = "80", ["gone"] = "1" };
        var producer = MusicSourcesFor.Producer(new FakeOneGenerator(generator), settings: rows);

        await producer.ProduceAsync(Request(Local, 30), CancellationToken.None);
        await producer.ProduceAsync(Request(Local, 30) with { Settings = new MusicSettingValues(new Dictionary<string, string> { ["steps"] = "120" }) },
            CancellationToken.None);

        var model = generator.Model(Local);
        generator.Requests[0].Settings.ShouldNotBeNull().Of(model.Settings[0]).ShouldBe("80", "the video's music step passes no values: the saved ones");
        generator.Requests[1].Settings.ShouldNotBeNull().Of(model.Settings[0]).ShouldBe("120", "the music page's panel values");
        model.Arguments(generator.Requests[0].Settings!).ShouldBe(["--steps", "80"], "a saved key the model no longer declares is not passed");
    }

    private MusicGenerationRequest Request(CatalogModel model, int seconds) =>
        new(new ResolvedModel(model, new ApiKey { Provider = model.Provider, Secret = "key" }, string.Empty), "calm strings", seconds, null, true,
            Path.Combine(_paths.WorkDirectory, "m-" + Guid.NewGuid().ToString("N")), MusicGenerationRules.DefaultSeed);
}
