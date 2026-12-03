using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Costs;
using TMConcept.Core.Hardware;
using TMConcept.Core.Keys;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Providers.Catalog;
using TMConcept.Tests.Engines;
using TMConcept.Tests.Storage;
using TMConcept.Core.Paths;

namespace TMConcept.Tests.Core;

/// <summary>
/// Music made for the concept (0.1.46, C5) without a model, a network or a graphics card: the local model's label and warning by card
/// (fake hardware), the price of a piece and the estimate's music line, the prompt from the plan's hints, the step that checks the model
/// before anything is paid for, makes the piece after the narration (the local one under the card's lock), spends its price and records
/// its licence; a failure stops the video with "music" and the queue's night mode goes on with the next video; a new version keeps the piece.
/// </summary>
public sealed class MusicGenerationTests : IDisposable
{
    private const long GiB = 1024L * 1024 * 1024;

    private static readonly CatalogModel Local = new()
    {
        Provider = ModelProviders.Local, Id = "ace-step-1.5", Name = "ACE-Step 1.5", Capabilities = ModelCapability.Music, License = "mit", MinVideoMemoryGb = 4,
        MemoryGb = 16,
    };

    private static readonly CatalogModel Clip = new()
    {
        Provider = "google", Id = "lyria-3-clip-preview", Name = "Lyria 3 Clip", Capabilities = ModelCapability.Music, MusicUsdPerPiece = 0.04m, MusicSeconds = 30,
    };

    private static readonly CatalogModel Song = new()
    {
        Provider = "google", Id = "lyria-3.5", Name = "Lyria 3.5", Capabilities = ModelCapability.Music, MusicUsdPerPiece = 0.08m,
    };

    private static readonly CatalogModel Eleven = new()
    {
        Provider = "elevenlabs", Id = "music_v1", Name = "Eleven Music", Capabilities = ModelCapability.Music, MusicUsdPerMinute = 0.15m,
    };

    private static readonly Guid VideoId = Guid.NewGuid();

    // The bed words of an empty profile form, read through the builder's contract (review of music 3).
    private static readonly string Bed = new MusicPromptBuilder().BedNote;

    private readonly TempPaths _paths = new();

    // "Müziklerim" of these tests (music 3: every piece a video makes is kept there).
    private readonly Fakes.FakeMyMusic _mine = new();

    public void Dispose() => _paths.Dispose();

    [Fact]
    public void TheLocalModelIsMarkedNvidiaOnlyOnAnotherCardAndUnverifiedOnLinux()
    {
        var nvidia = new GpuReport([new GpuAdapter(GpuVendor.Nvidia, "RTX", 8 * GiB)], true, true);
        var amd = new GpuReport([new GpuAdapter(GpuVendor.Amd, "Radeon", 16 * GiB)], false, true);
        var intel = new GpuReport([new GpuAdapter(GpuVendor.Intel, "Arc", 8 * GiB)], false, true);

        new LocalMusicSupport().Of(nvidia, linux: false).NvidiaOnly.ShouldBeFalse();
        new LocalMusicSupport().Of(amd, linux: false).NvidiaOnly.ShouldBeTrue("an AMD card gets the label and the warning");
        new LocalMusicSupport().Of(intel, linux: false).NvidiaOnly.ShouldBeTrue();
        new LocalMusicSupport().Of(GpuReport.None, linux: false).NvidiaOnly.ShouldBeTrue("no card at all");
        new LocalMusicSupport().Of(nvidia, linux: true).Linux.ShouldBeTrue("never tried on Linux");
        new LocalMusicSupport().Of(nvidia, linux: false).Linux.ShouldBeFalse();
    }

    [Fact]
    public void APieceCostsItsPriceUpToTheModelsLongest()
    {
        // One piece (music 1: a longer length is several pieces, MusicLengthTests checks the producer's sum).
        var price = new PriceOnly();
        price.Estimate(Clip, 95).Seconds.ShouldBe(30, "Lyria 3 Clip always makes 30 s");
        price.Estimate(Clip, 30).Usd.ShouldBe(0.04m);
        price.Estimate(Clip, 30).Exact.ShouldBeTrue();
        price.Estimate(Song, 300).Usd.ShouldBe(0.08m, "one song whatever the video's length");

        price.Estimate(Eleven, 44.2).Seconds.ShouldBe(45);
        price.Estimate(Eleven, 45).Usd.ShouldBe(0.1125m);
        price.Estimate(Eleven, 45).Exact.ShouldBeFalse("a price per minute is worked out from the length");
        price.Estimate(Eleven, 900).Seconds.ShouldBe(600, "one piece is at most the model's longest (ElevenLabs' API: 600 s)");
        price.Estimate(Eleven, 120).Usd.ShouldBe(0.3m);
        price.Estimate(Eleven, 900).Usd.ShouldBe(1.5m, "the 600 s piece");
        price.Estimate(Eleven, 2).Seconds.ShouldBe(MusicGenerationRules.MinSeconds);

        price.Estimate(Local, 60).Usd.ShouldBe(0, "the local model costs nothing");
    }

    [Fact]
    public void TheEstimateCountsOnePieceOfTheTemplatesMusicModel()
    {
        var catalog = new EmbeddedModelCatalog();
        var estimator = Styled.Estimator(MusicSourcesFor.Of(new CatalogGenerators(catalog)));
        var profile = new Profile { Name = "P" };
        var concept = new Concept { ProfileId = profile.Id, Title = "Greek fire", Summary = "s", Content = "The story of the siege of 672 in a few words.", Language = "en" };
        VideoSettings Style(MusicSource source, string generator) => Styled.Of(new VideoStyle { Name = "S" }, music: new VideoMusic { Source = source, Generator = generator });

        var none = estimator.Estimate([concept], profile, null, null, null, null, subtitles: true, Style(MusicSource.Off, string.Empty));
        var clip = estimator.Estimate([concept], profile, null, null, null, null, subtitles: true, Style(MusicSource.Generate, "google/lyria-3-clip-preview"));
        var eleven = estimator.Estimate([concept], profile, null, null, null, null, subtitles: true, Style(MusicSource.Generate, "elevenlabs/music_v1"));
        var local = estimator.Estimate([concept], profile, null, null, null, null, subtitles: true, Style(MusicSource.Generate, "local/ace-step-1.5"));

        none.MinUsd.ShouldBe(0);
        clip.MinUsd.ShouldBe(0.04m, "the catalog's price of one Lyria 3 Clip piece");
        clip.MaxUsd.ShouldBe(0.04m);
        eleven.MinUsd.ShouldBe(0.025m, "the shortest piece, 10 s at $0.15 a minute");
        local.MaxUsd.ShouldBe(0);
        Styled.Estimator().Estimate([concept], profile, null, null, null, null, true, Style(MusicSource.Generate,
            "google/lyria-3-clip-preview")).MinUsd.ShouldBe(0, "without the music sources the music is not counted");
    }

    [Fact]
    public void TheCatalogKnowsTheMusicModelsWithTheirPrices()
    {
        var catalog = new EmbeddedModelCatalog();
        var music = catalog.All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music)).ToDictionary(m => ModelBase.KeyOf(m));

        // 28 Nov 2026: the MusicGen, MAGNeT and AudioLDM 2 families as well (one catalog row per pinned model, LocalMusicTests).
        var families = RegisteredMusicFamilies.All.SelectMany(f => f.Variants).Select(v => "local/" + v.Id);
        music.Keys.ShouldBe(["local/ace-step-1.5", "local/program-score", "google/lyria-3-clip-preview", "google/lyria-3.5", "elevenlabs/music_v1", .. families],
            ignoreOrder: true);
        music["google/lyria-3-clip-preview"].MusicUsdPerPiece.ShouldBe(0.04m);
        music["google/lyria-3-clip-preview"].MusicSeconds.ShouldBe(30);
        music["google/lyria-3.5"].MusicUsdPerPiece.ShouldBe(0.08m);
        music["elevenlabs/music_v1"].MusicUsdPerMinute.ShouldBe(0.15m);
        music["local/ace-step-1.5"].Requires.ShouldBe([TMConcept.Core.Components.ComponentCodes.MusicEnvironment, TMConcept.Core.Components.ComponentCodes.MusicModel]);
        TMConcept.Core.Components.ComponentCodes.MusicEnvironment.ShouldStartWith(TMConcept.Core.Components.ComponentCodes.PythonEnvironmentPrefix);
        VideoCostBreakdown.Order.ShouldContain(PipelineSteps.Music);
    }

    [Fact]
    public void TheHintsFillWhatTheProfilesFormLeavesOpenAndAskForNoWords()
    {
        // Music 3: the profile's form leads; the scene plan's hints (the app's own tag words only) fill the mood, the genre of a form without
        // words, the tempo; an empty form is the bed the app made before the form.
        MusicHint Hint(string mood, string style, string tempo) => new() { Mood = mood, Style = style, Tempo = tempo };
        var hints = new MusicHint?[] { Hint("dark", "orchestral", "slow"), null, Hint("tense", "orchestral", "slow"), Hint("dark", "made up words", "fast") };
        var brief = new VideoMusicBrief(new MusicPromptBuilder());

        var empty = brief.Of(new VideoMusic(), hints, Styled.Tempos.Of(NarrationTempo.Natural));

        empty.Form.Prompt.ShouldBe(Bed);
        empty.Form.Moods.ShouldBe(["dark"]);
        empty.Form.Genre.ShouldBe("orchestral");
        empty.Form.Bpm.ShouldBe(72, "slow");
        empty.Form.Instrumental.ShouldBeTrue("a new form sings nothing over the narration");
        empty.Bpm.ShouldBe(72);
        empty.Theme.ShouldBe("dark orchestral");
        var sent = new Fakes.FakeMusicModel(Clip, Fakes.FakeMusicModel.Anything).Compose(empty.Form, empty.Names, 0, new MusicLyricsReader());
        sent.Text.ShouldStartWith(Bed);
        sent.Text.ShouldContain("orchestral, dark");
        sent.Text.ShouldContain("about 72 BPM");
        sent.Text.ShouldContain("no vocals");
        sent.Text.ShouldNotContain("made up", Case.Insensitive, "only the app's own tag words reach the model");
        new MusicPromptBuilder().Bpm("slow").ShouldBe(72);

        var plain = brief.Of(new VideoMusic(), [], Styled.Tempos.Of(NarrationTempo.Tight));
        plain.Form.Moods.ShouldBe([MusicPromptBuilder.DefaultMood]);
        plain.Form.Genre.ShouldBe(MusicPromptBuilder.DefaultStyle);
        plain.Form.Bpm.ShouldBe(132, "without hints the template's tempo decides");

        // The user's words and choices are sent as written: the hints add only the mood the form leaves open and the tempo it does not ask.
        var asked = new VideoMusic { Form = new MusicPromptForm { Prompt = "anatolian folk with bağlama", Instruments = ["bağlama"] } };
        var mine = brief.Of(asked, hints, Styled.Tempos.Of(NarrationTempo.Natural));
        mine.Form.Prompt.ShouldBe("anatolian folk with bağlama");
        mine.Form.Genre.ShouldBeEmpty("the user's words say the style");
        mine.Form.Moods.ShouldBe(["dark"]);
        mine.Form.Instruments.ShouldBe(["bağlama"]);
        mine.Theme.ShouldBe("anatolian folk with bağlama");

        var full = new VideoMusic { Form = new MusicPromptForm { Genre = "jazz", GenreMinBpm = 90, GenreMaxBpm = 140, Moods = ["playful"], Instrumental = false } };
        var chosen = brief.Of(full, hints, Styled.Tempos.Of(NarrationTempo.Natural));
        chosen.Form.Prompt.ShouldBe(Bed, "no words: the bed words");
        chosen.Form.Genre.ShouldBe("jazz");
        chosen.Form.Moods.ShouldBe(["playful"]);
        chosen.Form.Bpm.ShouldBeNull("the genre's range is the tempo");
        chosen.Form.Instrumental.ShouldBeFalse("the form's own choice");
        chosen.Theme.ShouldBe("jazz playful");
    }

    [Fact]
    public void AVideosPieceIsNamedAfterTheVideoAndItsTheme()
    {
        var keeper = new VideoMusicKeeper(new Fakes.FakeMyMusic(), NullLogger<VideoMusicKeeper>.Instance);

        keeper.TitleOf("Bizans'ın son günü", "dark orchestral").ShouldBe("Bizans'ın son günü — dark orchestral");
        var title = keeper.TitleOf("İstanbul'un fethi ve surların son yedi haftasının hikâyesi", "epic cinematic battle music with war drums and a big choir");
        title.ShouldBe("İstanbul'un fethi ve surların… — epic cinematic battle music with war…");
        title.Split(MusicGenerationRules.TitleSeparator)[0].Length.ShouldBeLessThanOrEqualTo(MusicGenerationRules.VideoTitleCharacters);
        title.Split(MusicGenerationRules.TitleSeparator)[1].Length.ShouldBeLessThanOrEqualTo(MusicGenerationRules.ThemeCharacters);
        keeper.TitleOf(string.Empty, "calm cinematic").ShouldBe("calm cinematic");
        keeper.TitleOf("Video\nwith a line", string.Empty).ShouldBe("Video with a line");
    }

    [Fact]
    public async Task ALocalModelThatIsNotInstalledStopsTheVideoBeforeAnythingIsPaidFor()
    {
        var generator = new FakeGenerator(Local) { Installed = false };
        var step = Step(generator);
        var style = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "local/ace-step-1.5" });

        var error = await Should.ThrowAsync<VideoException>(() => step.PrepareAsync(style, null, Work(), CancellationToken.None));

        error.Code.ShouldBe("music");
        generator.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task AMissingOrUnknownModelStopsTheVideo()
    {
        // Music 3: one generated source for the local and online models (no "fits its source" check any more); no model or one the catalog
        // does not know still stops the video before anything is paid for.
        var step = Step(new FakeGenerator(Clip));
        var none = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate });
        var gone = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "google/gone-model" });

        (await Should.ThrowAsync<VideoException>(() => step.PrepareAsync(none, null, Work(), CancellationToken.None))).Code.ShouldBe("music");
        (await Should.ThrowAsync<VideoException>(() => step.PrepareAsync(gone, null, Work(), CancellationToken.None))).Code.ShouldBe("music");
        Styled.MediaChecks.Problems(none.Media).ShouldContain(VideoStyleProblem.MusicModelMissing);
        Styled.MediaChecks.Problems(gone.Media).ShouldBeEmpty("a model is chosen; whether it is known is the start's question");
    }

    [Fact]
    public async Task AnOnlinePieceIsMadeAfterTheNarrationFromTheHintsAndItsPriceAndLicenceAreRecorded()
    {
        var generator = new FakeGenerator(Clip);
        var step = Step(generator);
        var style = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "google/lyria-3-clip-preview" });
        var work = Work();

        var prepared = (await step.PrepareAsync(style, null, work, CancellationToken.None)).ShouldNotBeNull();
        prepared.Automatic.ShouldBeTrue("the scene plan writes its music hints");
        prepared.Generate.ShouldNotBeNull().Key.Secret.ShouldBe("key");
        generator.Requests.ShouldBeEmpty("nothing is made before the narration and the plan");

        var input = Input(out var clips);
        input.Scenes[0].Plan = new TMConcept.Core.Plans.RenderPlan { Music = new MusicHint { Mood = "epic", Style = "cinematic", Tempo = "fast" } };
        var spent = new List<(decimal Usd, bool Exact)>();

        var settled = (await step.SettleAsync(prepared, style, input, clips, work, align: true, CancellationToken.None, (u, e) => spent.Add((u, e)),
                videoId: VideoId))
            .ShouldNotBeNull();

        var request = generator.Requests.ShouldHaveSingleItem();
        request.Prompt.ShouldStartWith(Bed, Case.Sensitive, "music 3: an empty profile form is the app's bed words");
        request.Prompt.ShouldContain("cinematic, epic", Case.Sensitive, "the hints' style and mood fill the empty form");
        request.Prompt.ShouldContain("about 132 BPM");
        request.Bpm.ShouldBe(132);
        request.Instrumental.ShouldBeTrue("the default: no words over the narration");
        request.Seconds.ShouldBe(30);
        spent.ShouldBe([(0.04m, true)]);

        // Music 3 (TODO (5)): the piece is kept in "Müziklerim", named after the video and its theme, linked to its video.
        var kept = _mine.Entries.ShouldHaveSingleItem();
        kept.Track.Title.ShouldBe("t — epic cinematic");
        kept.VideoId.ShouldBe(VideoId);
        kept.VideoTitle.ShouldBe("t");
        kept.Theme.ShouldBe("epic cinematic");
        kept.Model.ShouldBe("google/lyria-3-clip-preview");
        kept.Usd.ShouldBe(0.04m);
        kept.Track.File.ShouldNotBe(settled.File, "the collection keeps the made file; the video plays its own copy");
        settled.Generate.ShouldBeNull();
        settled.Entry.License.ShouldBe("generated: Lyria 3 Clip, google terms of use");
        settled.Entry.Artist.ShouldBe("Lyria 3 Clip");
        new AssetLedger(NullLogger<AssetLedger>.Instance).NeedsAttribution(settled.Entry).ShouldBeFalse();
        File.Exists(settled.File).ShouldBeTrue();
        settled.File.ShouldStartWith(Path.Combine(work, VideoFolders.Music));
    }

    [Fact]
    public async Task TheCodeModelGetsTheModelsGuideAndItsPieceFillsTheEmptyForm()
    {
        // Music 4 (3 Dec 2026; TODO "Müzik üretimi" (6)), end to end with fakes: the prepared music carries the model's guide, the scene planner
        // (review of music 4: the app's own planner with a fake code model, not a hand-made prompt) sends it and the piece's schema, and the
        // answer's whole piece goes through the reader's cleaning into the piece the music model gets (only the app's words).
        var generator = new FakeGenerator(Clip);
        var step = Step(generator);
        var style = ClipStyle();
        var work = Work();
        var prepared = (await step.PrepareAsync(style, null, work, CancellationToken.None)).ShouldNotBeNull();

        var guide = prepared.Guide.ShouldNotBeNull("generated music carries its model's guide");
        guide.Text.ShouldStartWith("Music model: Lyria 3 Clip. ");
        guide.Text.ShouldContain("- Singing: instrumental, no singing.\n", Case.Sensitive, "the form's default is instrumental");
        guide.Text.ShouldContain("- Length: up to 30 s in one run, always that length; a longer video gets up to 33 runs joined by short cross-fades.\n");
        guide.Fields.ShouldBe(MusicPromptField.Genre | MusicPromptField.Mood | MusicPromptField.Instruments | MusicPromptField.Tempo | MusicPromptField.Key
            | MusicPromptField.Structure);

        var input = Input(out var clips);
        const string answer = """
            {"scenes": [
              {"scene": 1, "base": "title", "music": {"mood": "epic", "style": "cinematic", "tempo": "fast", "start": true, "end": false, "transition": ""}},
              {"scene": 2, "base": "title", "music": {"mood": "epic", "style": "cinematic", "tempo": "fast", "start": false, "end": true, "transition": ""}}
            ],
             "music": {"genre": "synthwave", "moods": ["mysterious", "tense"], "instruments": ["synthesizer", "kazoo"], "bpm": 96, "key": "A minor",
                       "structure": "slow build to a climax"}}
            """;
        var chat = new TMConcept.Tests.Providers.FakeChat();
        for (var i = 0; i < 2; i++)
        {
            chat.Answer(_ => new TMConcept.Core.Chat.ChatResponse(answer, new TMConcept.Core.Chat.ChatUsage(100, 0, 0, 100), null, "end_turn", "r"));
        }

        var planner = new TMConcept.Core.Plans.ScenePlanner(chat, new CostCalculator(), Styled.PlanPrompt, Styled.PlanReader, Styled.Transitions, Styled.JsonRetry,
            NullLogger<TMConcept.Core.Plans.ScenePlanner>.Instance);
        var code = new ResolvedModel(new CatalogModel { Provider = "anthropic", Id = "test-model" }, new ApiKey { Secret = "fake-test-key-music-0123" }, string.Empty);
        await planner.PlanAsync(new TMConcept.Core.Plans.PlanRequest(code, null, input, style, [], [], work, VideoId, prepared.Guide,
            MusicHints: true), new VideoStepProgress([(VideoStepKind.Code, 1)], null), CancellationToken.None);

        var sent = chat.Requests[0];
        sent.System.ShouldContain(guide.Text + "Also describe the whole piece once in the top-level \"music\" object");
        sent.System.ShouldContain(guide.Ask);
        sent.Schema.ShouldNotBeNull()["properties"]!["music"]!["required"]!.ToJsonString()
            .ShouldBe("""["genre","moods","instruments","bpm","key","structure"]""");
        input.Scenes[0].Plan.ShouldNotBeNull().Music.ShouldNotBeNull().Piece.ShouldNotBeNull("the planner's cleaning keeps the piece");

        await step.SettleAsync(prepared, style, input, clips, work, align: true, CancellationToken.None, videoId: VideoId);

        var request = generator.Requests.ShouldHaveSingleItem();
        request.Prompt.ShouldBe(Bed + ", synthwave, mysterious, tense, with synthesizer, about 96 BPM, in A minor, structure: slow build to a climax, "
            + MusicPromptStyleBase.InstrumentalNote, "the empty form filled by the code model's details; an unknown instrument never reaches the model");
        request.Bpm.ShouldBe(96);
        _mine.Entries.ShouldHaveSingleItem().Theme.ShouldBe("synthwave mysterious tense");
    }

    [Fact]
    public async Task ASungLyriaClipFormIsGuidedAsOnePieceTheVideoLoops()
    {
        // Review of music 4: Lyria 3 Clip (30 s, its pieces joined, words of its own when there are none) with the form's "instrumental"
        // switched off sings by the app's one rule, so its guide says so and the length line is the planner's for a sung piece: one piece, a
        // longer video loops it (the guide had said "joined"). The same model with the default instrumental form is joined.
        var lyrics = new CatalogModel
        {
            Provider = Clip.Provider, Id = Clip.Id, Name = Clip.Name, Capabilities = Clip.Capabilities, MusicUsdPerPiece = Clip.MusicUsdPerPiece,
            MusicSeconds = Clip.MusicSeconds, MusicLyrics = true,
        };
        var generator = new FakeGenerator(Clip) { Abilities = new TMConcept.Providers.Music.LyriaClipMusicModel(lyrics).Abilities };
        var step = Step(generator);
        var sung = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic
        {
            Source = MusicSource.Generate, Generator = "google/lyria-3-clip-preview", Form = new MusicPromptForm { Instrumental = false },
        });

        var guide = (await step.PrepareAsync(sung, null, Work(), CancellationToken.None)).ShouldNotBeNull().Guide.ShouldNotBeNull();

        guide.Text.ShouldContain("- Singing: the piece is sung in any language, section tags [Verse] [Chorus] [Bridge].\n");
        guide.Text.ShouldContain("- Length: up to 30 s in one run, always that length; one piece, a longer video loops it.\n");
        guide.Text.ShouldNotContain("joined", Case.Sensitive);

        var instrumental = (await step.PrepareAsync(ClipStyle(), null, Work(), CancellationToken.None)).ShouldNotBeNull().Guide.ShouldNotBeNull();
        instrumental.Text.ShouldContain("- Singing: instrumental, no singing.\n");
        instrumental.Text.ShouldContain("; a longer video gets up to 33 runs joined by short cross-fades.\n");
    }

    [Fact]
    public async Task APieceThatCannotBeKeptIsSaidOnScreenAndTheVideoPlaysItsOwnCopy()
    {
        // Review of music 3: the keep failure through the step itself — the piece is paid for, the video goes on with its copy, the user is told.
        var logger = new TMConcept.Tests.Documents.RecordingLogger<VideoMusicKeeper>();
        var step = Step(new FakeGenerator(Clip), mine: new Fakes.FakeMyMusic { Fail = true }, keeperLog: logger);
        var style = ClipStyle();
        var work = Work();
        var prepared = (await step.PrepareAsync(style, null, work, CancellationToken.None)).ShouldNotBeNull();
        var input = Input(out var clips);
        var spent = new List<decimal>();

        var settled = (await step.SettleAsync(prepared, style, input, clips, work, align: true, CancellationToken.None, (u, _) => spent.Add(u),
            videoId: VideoId)).ShouldNotBeNull();

        File.Exists(settled.File).ShouldBeTrue("the video plays its own copy");
        settled.File.ShouldStartWith(Path.Combine(work, VideoFolders.Music));
        spent.ShouldBe([0.04m], "the piece is paid for");
        logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning && e.Event == TMConcept.Core.Activity.LogEvents.OnScreen, "said on screen, not silently");
        logger.All.ShouldContain("could not be kept in My music");
    }

    [Fact]
    public async Task AVideosPieceMovesIntoMyMusicAndTheVideoKeepsItsCopy()
    {
        // Review of music 3: the real order with the real collection — the video's copy is made, then the made file moves into "Müziklerim".
        using var store = Store();
        var step = Step(new FakeGenerator(Clip), mine: store);
        var style = ClipStyle();
        var work = Work();
        var prepared = (await step.PrepareAsync(style, null, work, CancellationToken.None)).ShouldNotBeNull();
        var input = Input(out var clips);

        var settled = (await step.SettleAsync(prepared, style, input, clips, work, align: true, CancellationToken.None, videoId: VideoId)).ShouldNotBeNull();

        var kept = (await store.ListAsync(CancellationToken.None)).ShouldHaveSingleItem();
        kept.Track.File.ShouldStartWith(store.Folder);
        kept.VideoId.ShouldBe(VideoId);
        File.Exists(settled.File).ShouldBeTrue("the video's work-folder copy stays");
        settled.File.ShouldStartWith(Path.Combine(work, VideoFolders.Music));
        (await File.ReadAllBytesAsync(kept.Track.File, TestContext.Current.CancellationToken))
            .ShouldBe(await File.ReadAllBytesAsync(settled.File, TestContext.Current.CancellationToken));
        Directory.EnumerateFiles(Path.Combine(work, MusicGenerationRules.WorkFolder), "*.mp3", SearchOption.AllDirectories)
            .ShouldBeEmpty("the made file moved into the collection");
    }

    [Fact]
    public async Task APieceKeptAsTheVideoIsStoppedIsStillListed()
    {
        // Review of music 3: keeping the paid piece cannot be canceled. A stop right after the video's copy (here while ffprobe reads the copy)
        // left the moved file in "Müziklerim" without a line in its list: a paid piece no list shows and no sweep removes.
        using var store = Store();
        using var stop = new CancellationTokenSource();
        var step = Step(new FakeGenerator(Clip), mine: store, copied: new StoppingMedia(stop));
        var style = ClipStyle();
        var work = Work();
        var prepared = (await step.PrepareAsync(style, null, work, CancellationToken.None)).ShouldNotBeNull();
        var input = Input(out var clips);

        try
        {
            await step.SettleAsync(prepared, style, input, clips, work, align: true, stop.Token, videoId: VideoId);
        }
        catch (OperationCanceledException)
        {
            // The video may stop after the piece is kept; the piece must not be lost.
        }

        stop.IsCancellationRequested.ShouldBeTrue("the stop came before the piece was kept");
        var kept = (await store.ListAsync(CancellationToken.None)).ShouldHaveSingleItem("the paid piece is listed");
        Directory.GetFiles(store.Folder).Where(f => Path.GetFileName(f) != MusicLibraryRules.MineIndex)
            .ShouldBe([kept.Track.File], "no file in the folder without a line in the list");
    }

    [Fact]
    public async Task TheLocalPieceIsMadeUnderTheGraphicsCardsLock()
    {
        var gpu = new ImageBackendTests.FakeCoordinator();
        var generator = new FakeGenerator(Local) { Gpu = gpu };
        var step = Step(generator, gpu);
        var style = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "local/ace-step-1.5" });
        var work = Work();
        var prepared = (await step.PrepareAsync(style, null, work, CancellationToken.None)).ShouldNotBeNull();
        var input = Input(out var clips);
        var spent = 0;

        var settled = (await step.SettleAsync(prepared, style, input, clips, work, align: true, CancellationToken.None, (_, _) => spent++)).ShouldNotBeNull();

        gpu.Leased.ShouldBe(["local/ace-step-1.5"]);
        generator.HeldDuring.ShouldBe([1], "the piece is made while the lease is held");
        gpu.Held.ShouldBe(0, "the lease is given back");
        spent.ShouldBe(0, "the local model costs nothing");
        settled.Entry.License.ShouldBe("generated: ACE-Step 1.5, MIT");
    }

    [Fact]
    public async Task AFailedPieceStopsTheVideoWithMusic()
    {
        var generator = new FakeGenerator(Eleven) { Fail = true };
        var step = Step(generator);
        var style = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "elevenlabs/music_v1" });
        var work = Work();
        var prepared = (await step.PrepareAsync(style, null, work, CancellationToken.None)).ShouldNotBeNull();
        var input = Input(out var clips);

        var error = await Should.ThrowAsync<VideoException>(() => step.SettleAsync(prepared, style, input, clips, work, align: true, CancellationToken.None));

        error.Code.ShouldBe("music");
        error.InnerException.ShouldBeOfType<MusicGenerationException>();
    }

    [Fact]
    public async Task InNightModeAFailedPieceLetsTheQueueGoOnWithTheNextVideo()
    {
        var generator = new FakeGenerator(Clip) { FailFirst = 1 };
        var step = Step(generator);
        var style = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "google/lyria-3-clip-preview" });
        var items = new Queue<string>(["video 1", "video 2"]);
        var failures = new List<string>();

        async Task<QueueItemOutcome> MakeAsync(string item, CancellationToken token)
        {
            // As the video page does: a VideoException is a failed video (shown), anything else is not expected here.
            try
            {
                var work = Work();
                var prepared = await step.PrepareAsync(style, null, work, token);
                var input = Input(out var clips);
                await step.SettleAsync(prepared, style, input, clips, work, align: true, token);
                return QueueItemOutcome.Made;
            }
            catch (VideoException ex)
            {
                failures.Add(item + ":" + ex.Code);
                return QueueItemOutcome.Failed;
            }
        }

        var clock = new CountingTimeProvider();
        var run = new VideoQueueRunner(clock, NullLogger<VideoQueueRunner>.Instance, new MemoryShortfallScope())
            .RunAsync(_ => Task.FromResult(items.Count > 0 ? items.Dequeue() : null), MakeAsync, () => true, CancellationToken.None);
        while (!run.IsCompleted)
        {
            clock.Advance(VideoQueueRunner.NightGap);
            await Task.Delay(2, TestContext.Current.CancellationToken);
        }

        var result = await run;
        failures.ShouldBe(["video 1:music"]);
        result.End.ShouldBe(QueueRunEnd.Done, "night mode goes on after the failure");
        result.Made.ShouldBe(1);
        result.Failed.ShouldBe(1);

        // Night mode off: the first failure stops the queue.
        generator.FailFirst = 1;
        items = new Queue<string>(["video 3", "video 4"]);
        var stopped = await new VideoQueueRunner(clock, NullLogger<VideoQueueRunner>.Instance, new MemoryShortfallScope())
            .RunAsync(_ => Task.FromResult(items.Count > 0 ? items.Dequeue() : null), MakeAsync, () => false, CancellationToken.None);
        stopped.End.ShouldBe(QueueRunEnd.Failed);
        items.Count.ShouldBe(1, "video 4 is not made");
    }

    [Fact]
    public async Task ANewVersionKeepsThePieceAndDoesNotMakeItAgain()
    {
        var generator = new FakeGenerator(Clip);
        var step = Step(generator);
        var style = Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "google/lyria-3-clip-preview" });
        var version = Path.Combine(_paths.DataDirectory, "library", "v1");
        Directory.CreateDirectory(Path.Combine(version, VideoFolders.Music));
        await File.WriteAllBytesAsync(Path.Combine(version, VideoFolders.Music, "lyria.mp3"), [1, 2, 3], TestContext.Current.CancellationToken);
        var kept = new MusicAssetEntries().Generated(Clip);
        kept.File = "lyria.mp3";
        await new AssetLedger(NullLogger<AssetLedger>.Instance).WriteAsync(version, [kept], CancellationToken.None);
        var work = Work();

        var prepared = (await step.PrepareAsync(style, version, work, CancellationToken.None)).ShouldNotBeNull();
        var input = Input(out var clips);
        var spent = 0;
        var settled = (await step.SettleAsync(prepared, style, input, clips, work, align: true, CancellationToken.None, (_, _) => spent++)).ShouldNotBeNull();

        prepared.Generate.ShouldBeNull("the version's piece is used");
        prepared.Automatic.ShouldBeFalse();
        generator.Requests.ShouldBeEmpty("no new piece, nothing paid");
        spent.ShouldBe(0);
        settled.Entry.License.ShouldBe(kept.License, "the licence record goes with the piece");
    }

    private VideoMusicStep Step(FakeGenerator generator, IGpuCoordinator? gpu = null, IMyMusic? mine = null, ILogger<VideoMusicKeeper>? keeperLog = null,
        IMediaTools? copied = null)
    {
        var generators = new FakeGenerators(generator);
        var pieces = new MusicPieceRunner(gpu ?? new ImageBackendTests.FakeCoordinator(), NullLogger<MusicPieceRunner>.Instance);
        var producer = MusicSourcesFor.Producer(generators, pieces);
        return new(new EmptyLibrary(), new UnreadableAudio(), new TMConcept.Core.Music.MusicAssetEntries(), new VideoMusicBrief(new MusicPromptBuilder()),
            new TMConcept.Core.Speech.NarrationSilence(new TMConcept.Core.Speech.WaveFile()), NullLogger<VideoMusicStep>.Instance,
            MusicSourcesFor.Of(generators, new EmptyLibrary(), new MinuteMedia(), pieces), producer,
            new MusicFileCopier(copied ?? new MinuteMedia(), NullLogger<MusicFileCopier>.Instance, new FileCopier()), Styled.Tempos,
            new AssetLedger(NullLogger<AssetLedger>.Instance), new MusicMatcher(), new MusicRequestComposer(producer, new MusicLyricsReader()),
            new VideoMusicKeeper(mine ?? _mine, keeperLog ?? NullLogger<VideoMusicKeeper>.Instance));
    }

    // The real "Müziklerim" in this test's data folder (review of music 3: the real move and list write through the step).
    private MyMusicStore Store() =>
        new(_paths, new MinuteMedia(), new NoDiscard(), NullLogger<MyMusicStore>.Instance, new FileCopier());

    private static VideoSettings ClipStyle() =>
        Styled.Of(new VideoStyle { Name = "M" }, music: new VideoMusic { Source = MusicSource.Generate, Generator = "google/lyria-3-clip-preview" });

    private string Work()
    {
        var work = Path.Combine(_paths.WorkDirectory, "w-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        return work;
    }

    private static RenderInput Input(out IReadOnlyList<SpeechClip?> clips)
    {
        clips = [null, null];
        return RenderInputBuilder.Build("t", "en", [new RenderSceneSource("v", "c", string.Empty, 4000), new RenderSceneSource("v", "c", string.Empty, 4000)],
            1080, 1920, 30);
    }

    /// <summary>The music models of one fake generator, with a key for an online one.</summary>
    private sealed class FakeGenerators(FakeGenerator generator) : IMusicGenerators
    {
        public IReadOnlyList<CatalogModel> Models => [generator.Entry];

        public CatalogModel? Find(string key) => key == ModelBase.KeyOf(generator.Entry) ? generator.Entry
            : key == ModelBase.KeyOf(Clip) ? Clip
            : null;

        public bool Ready(CatalogModel model) => generator.Ready(model);

        public Task<ResolvedModel> ResolveAsync(CatalogModel model, CancellationToken cancellationToken) =>
            Task.FromResult(new ResolvedModel(model, new ApiKey { Provider = model.Provider, Secret = "key" }, string.Empty));

        public IAudioGenerator? For(CatalogModel model) => generator.Handles(model, AudioKind.Music) ? generator : null;
    }

    /// <summary>Only the shared length and price rules (no piece is made).</summary>
    private sealed class PriceOnly : AudioGeneratorBase
    {
        public override AudioKind Kinds => AudioKind.Music;

        public override bool Ready(CatalogModel model) => true;

        public override Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("No piece is made in these tests.");

        protected override bool Makes(CatalogModel model) => true;

        // A clip's fixed length is its model's (the fake's default for a catalog length); the longest piece of the rest is ElevenLabs' API.
        protected override IMusicModel Describe(CatalogModel model) =>
            new TMConcept.Tests.Fakes.FakeMusicModel(model, model.MusicSeconds > 0
                ? null
                : new MusicAbilities(600, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.AnyLanguage));
    }

    /// <summary>The catalog's music models, each priced by the shared rules (the app registers a generator for every one).</summary>
    private sealed class CatalogGenerators(IModelCatalog catalog) : IMusicGenerators
    {
        private readonly PriceOnly _price = new();

        public IReadOnlyList<CatalogModel> Models => catalog.All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music)).ToList();

        public CatalogModel? Find(string key) => Models.FirstOrDefault(m => ModelBase.KeyOf(m) == key);

        public bool Ready(CatalogModel model) => true;

        public Task<ResolvedModel> ResolveAsync(CatalogModel model, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("No key in these tests.");

        public IAudioGenerator? For(CatalogModel model) => _price;
    }

    /// <summary>Writes a small file as the piece (no model, no network); counts the requests; fails when told to.</summary>
    private sealed class FakeGenerator(CatalogModel model) : AudioGeneratorBase
    {
        public CatalogModel Entry => model;

        public IMusicAbilities? Abilities { get; init; }

        public bool Installed { get; init; } = true;

        public bool Fail { get; init; }

        public int FailFirst { get; set; }

        public ImageBackendTests.FakeCoordinator? Gpu { get; init; }

        public List<MusicGenerationRequest> Requests { get; } = [];

        public List<int> HeldDuring { get; } = [];

        public override AudioKind Kinds => AudioKind.Music;

        public override bool Ready(CatalogModel other) => Makes(other) && Installed;

        protected override bool Makes(CatalogModel other) => ModelBase.KeyOf(other) == ModelBase.KeyOf(model);

        protected override IMusicModel Describe(CatalogModel other) => new TMConcept.Tests.Fakes.FakeMusicModel(other, Abilities);

        public override async Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (Fail || FailFirst-- > 0)
            {
                throw new MusicGenerationException("the model ended badly") { Code = MusicFailure.Process };
            }

            HeldDuring.Add(Gpu?.Held ?? 0);
            var file = Path.Combine(request.OutputFolder, model.Provider == ModelProviders.Local ? "piece.wav" : "lyria.mp3");
            await File.WriteAllBytesAsync(file, [1, 2, 3, 4], cancellationToken);
            return Made(file, model, request.Seconds);
        }
    }

    /// <summary>ffprobe that reads a minute from any file.</summary>
    private sealed class MinuteMedia : IMediaTools
    {
        public IReadOnlyList<string> RequiredComponents { get; } = [];

        public Task MuxAsync(string folder, MuxRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<long?> AudioDurationAsync(string file, CancellationToken cancellationToken) => Task.FromResult<long?>(60_000);

        public Task<bool> ThumbnailAsync(string video, string jpeg, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<FramePixels?>> SampleAsync(string file, IReadOnlyList<long> atMs, FrameRegion region, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    /// <summary>ffprobe that reads a minute and stops the video while it reads (the user's stop right before the piece is kept).</summary>
    private sealed class StoppingMedia(CancellationTokenSource stop) : IMediaTools
    {
        public IReadOnlyList<string> RequiredComponents { get; } = [];

        public Task MuxAsync(string folder, MuxRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<long?> AudioDurationAsync(string file, CancellationToken cancellationToken)
        {
            stop.Cancel();
            return Task.FromResult<long?>(60_000);
        }

        public Task<bool> ThumbnailAsync(string video, string jpeg, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<FramePixels?>> SampleAsync(string file, IReadOnlyList<long> atMs, FrameRegion region, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    /// <summary>Deletes nothing (no test here removes a piece from the collection).</summary>
    private sealed class NoDiscard : TMConcept.Core.DiskSpace.IFolderDiscard
    {
        public Task DiscardAsync(string path, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DiscardAsync(string path, IProgress<long>? deletedBytes, CancellationToken cancellationToken) => throw new NotSupportedException();

        public bool Owns(string path) => false;
    }

    /// <summary>An ffmpeg that cannot read the piece for its beats (it plays as it is).</summary>
    private sealed class UnreadableAudio : IMusicAudio
    {
        public Task<float[]?> ReadMonoAsync(string file, int sampleRate, int maxSeconds, string work, CancellationToken cancellationToken) =>
            Task.FromResult<float[]?>(null);

        public Task<bool> RenderBedAsync(string file, MusicBed bed, string output, CancellationToken cancellationToken) => Task.FromResult(false);
    }

    /// <summary>No ready library.</summary>
    private sealed class EmptyLibrary : IMusicLibrary
    {
        public IReadOnlyList<MusicTrack> Tracks => [];

        public string Folder => string.Empty;

        public string PickedFolder => string.Empty;

        public bool Ready => false;

        public string? FileOf(MusicTrack track) => null;
    }
}
