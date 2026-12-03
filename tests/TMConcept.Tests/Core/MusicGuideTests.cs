using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Images;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Tests.Fakes;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Core;

/// <summary>
/// Music 4 (3 Dec 2026; TODO "Müzik üretimi" (6)): the video's coding model gets the chosen music model's short guide, written from the model's
/// own data only, and asks the whole piece in the app's words. The guide's text, the piece's format (its lines, its JSON shape, its reading:
/// a word outside the vocabulary is dropped), the plan prompt's part (byte for byte; nothing with music off or with library music), the plan
/// answer's top-level piece, the image prompt call's music object, and the brief that lets the user's form lead. Review of music 4: the
/// singing and length lines follow the app's one "sung" rule and the length planner, every field is named in the one field table, and the
/// scene planner is run with a fake model (the guide in the sent system text, the piece's object in the sent schema, the piece through the
/// reader's cleaning and a long video's parts).
/// </summary>
public sealed partial class MusicGuideTests
{
    private static readonly CatalogModel Entry = new() { Provider = ModelProviders.Local, Id = "fake-music", Name = "Fake Music", Capabilities = ModelCapability.Music };

    private static readonly MusicGuide Guide = new("Music model: Fake Music. GUIDE\n", "- \"genre\": ASK\n", MusicPromptField.Genre | MusicPromptField.Tempo);

    private static readonly IMusicPromptBuilder Prompts = new MusicPromptBuilder();

    [Fact]
    public void TheGuideIsWrittenFromTheModelsOwnDataWithTheValuesInUse()
    {
        var model = new FakeMusicModel(Entry,
            new MusicAbilities(30, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly)
            {
                NegativePrompt = true, RecommendedNegative = "Low quality.", Fields = MusicAbilities.Described | MusicPromptField.Exclusions | MusicPromptField.Tempo,
            },
            m =>
            {
                m.AddNumber("steps", 10, 200, 5, 0, 50);
                m.AddChoice("top_k", string.Empty, string.Empty, "C Major");
            });
        var values = new MusicSettingValues(new Dictionary<string, string>(StringComparer.Ordinal) { ["steps"] = "80" });

        Styled.MusicGuides.Write(model, values, sung: false).ShouldBe(
            "Music model: Fake Music. It makes the piece after this call from what you describe; the app writes its prompt.\n"
            + "- Prompt language: en only (ISO 639-1).\n"
            + "- Prompt layout: one description of short phrases separated by commas (\"with\" before the instruments, the tempo and key in words: "
            + "\"about 120 BPM\", \"in A minor\").\n"
            + "- It reads: themes, themes to leave out, genre, moods, instruments, tempo, a negative prompt (recommended: \"Low quality.\").\n"
            + "- Singing: instrumental, no singing.\n"
            + "- Length: up to 30 s in one run, made at the asked length; a longer video gets up to 33 runs joined by short cross-fades.\n"
            + "- Settings (the user's, passed as they are): steps 80 (recommended 50), top k auto (recommended auto).\n");
    }

    [Fact]
    public void ASungPieceSaysItsLanguagesAndTagsAndAnInstrumentalOneDoesNot()
    {
        var model = new FakeMusicModel(Entry, new MusicAbilities(30, 30, MusicLengthKind.Fixed, MusicAbilities.AnyLanguage)
        {
            Lyrics = true, WritesLyrics = true, LyricLanguages = ["tr", "en"], JoinsPieces = false, Fields = MusicPromptField.Vocal,
            LyricTags = [new MusicLyricTag("verse", "[Verse]"), new MusicLyricTag("chorus", "[Chorus]")],
        });

        var sung = Styled.MusicGuides.Write(model, MusicSettingValues.Recommended, sung: true);
        sung.ShouldContain("- Prompt language: any language.\n");
        sung.ShouldContain("- It reads: voice.\n");
        sung.ShouldContain("- Singing: the piece is sung in tr, en (ISO 639-1), section tags [Verse] [Chorus].\n");
        sung.ShouldContain("- Length: up to 30 s in one run, always that length; one piece, a longer video loops it.\n");
        sung.ShouldContain("- Settings (the user's, passed as they are): none.\n");

        // The same singing model with an instrumental form (the form's default): the guide never says it sings.
        var instrumental = Styled.MusicGuides.Write(model, MusicSettingValues.Recommended, sung: false);
        instrumental.ShouldContain("- Singing: instrumental, no singing.\n");
        instrumental.ShouldNotContain("sung in", Case.Sensitive);
        instrumental.ShouldContain("- Length: up to 30 s in one run, always that length; one piece, a longer video loops it.\n", Case.Sensitive,
            "a model whose pieces are not joined is one piece either way");
    }

    [Fact]
    public void TheLengthLineIsTheLengthPlannersPlanOfTheLongestVideo()
    {
        // A joining model: a sung piece is one piece (words are not sung twice), an instrumental one is joined up to the planner's count, and a
        // model with short runs stops at MaxPieces and loops past what they reach (MAGNeT's 10 s: 64 runs, 514 s).
        var joining = new FakeMusicModel(Entry, new MusicAbilities(30, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.AnyLanguage)
        {
            Lyrics = true, WritesLyrics = true,
        });
        Line(joining, sung: true).ShouldBe("- Length: up to 30 s in one run, made at the asked length; one piece, a longer video loops it.");
        Line(joining, sung: false).ShouldBe("- Length: up to 30 s in one run, made at the asked length; a longer video gets up to 33 runs joined by short cross-fades.");

        var short10 = new FakeMusicModel(Entry, new MusicAbilities(10, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.AnyLanguage));
        Line(short10, sung: false).ShouldBe("- Length: up to 10 s in one run, made at the asked length; a longer video gets up to 64 runs joined by short "
            + "cross-fades, a video longer than 514 s loops the joined piece.");
        new MusicLengthPlanner().Plan(short10.Abilities, MusicGenerationRules.MaxSeconds, sung: false).Pieces.Count.ShouldBe(MusicGenerationRules.MaxPieces);

        var whole = new FakeMusicModel(Entry, new MusicAbilities(MusicGenerationRules.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Asked,
            MusicAbilities.AnyLanguage));
        Line(whole, sung: false).ShouldEndWith("; one run covers any video.");

        static string Line(FakeMusicModel model, bool sung) =>
            Styled.MusicGuides.Write(model, MusicSettingValues.Recommended, sung).Split('\n').Single(l => l.StartsWith("- Length:", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryLengthKindHasItsWords()
    {
        foreach (var kind in Enum.GetValues<MusicLengthKind>())
        {
            var model = new FakeMusicModel(Entry, new MusicAbilities(60, MusicAbilities.NoShortest, kind, MusicAbilities.AnyLanguage));
            Styled.MusicGuides.Write(model, MusicSettingValues.Recommended, sung: false).ShouldContain("- Length: up to 60 s in one run, ", Case.Sensitive,
                kind.ToString());
        }
    }

    [Fact]
    public void EveryDetailFieldIsNamedInTheOneFieldTable()
    {
        // Review of music 4: the guide's names come from the piece format's table, the same rows that ask the writable fields.
        foreach (var field in Enum.GetValues<MusicPromptField>().Where(f => f != MusicPromptField.None))
        {
            Styled.MusicPieces.Names(field).ShouldHaveSingleItem(field.ToString());
        }

        Styled.MusicPieces.Names(FakeMusicModel.AllFields)
            .ShouldBe(["themes", "themes to leave out", "genre", "moods", "instruments", "tempo", "key", "voice", "structure"], "the form's order");
        Styled.MusicPieces.Names(MusicPromptField.Vocal | MusicPromptField.Themes | MusicPromptField.Tempo).ShouldBe(["themes", "tempo", "voice"]);
        Styled.MusicPieces.Names(MusicPromptField.None).ShouldBeEmpty();
    }

    [Fact]
    public void ThePieceAsksOnlyTheFieldsTheModelReadsThatTheAppsWordsCanSay()
    {
        var pieces = Styled.MusicPieces;
        pieces.Writable(FakeMusicModel.AllFields).ShouldBe(MusicPromptField.Genre | MusicPromptField.Mood | MusicPromptField.Instruments | MusicPromptField.Tempo
            | MusicPromptField.Key | MusicPromptField.Structure, "the free themes, the exclusions and the voice stay the user's");
        pieces.Writable(MusicPromptField.Themes | MusicPromptField.Vocal).ShouldBe(MusicPromptField.None);
        pieces.Ask(MusicPromptField.None).ShouldBeEmpty();
        pieces.Properties(MusicPromptField.None).Count.ShouldBe(0);

        pieces.Ask(MusicPromptField.Tempo | MusicPromptField.Key).ShouldBe(
            "- \"bpm\": the tempo in beats per minute, 40 to 200 (0 = the genre's usual tempo)\n"
            + "- \"key\": one of C major, C minor, C# major, C# minor, D major, D minor, Eb major, Eb minor, E major, E minor, F major, F minor, F# major, "
            + "F# minor, G major, G minor, Ab major, Ab minor, A major, A minor, Bb major, Bb minor, B major, B minor (\"\" = none)\n");
        var all = pieces.Ask(FakeMusicModel.AllFields);
        all.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split(':')[0])
            .ShouldBe(["- \"genre\"", "- \"moods\"", "- \"instruments\"", "- \"bpm\"", "- \"key\"", "- \"structure\""]);
        all.ShouldContain("lo-fi hip hop");
        all.ShouldContain("\"intro, verse, chorus, verse, chorus, outro\"; \"slow build to a climax\"");
        pieces.Properties(MusicPromptField.Mood | MusicPromptField.Tempo).ToJsonString()
            .ShouldBe("""{"moods":{"type":"array","items":{"type":"string"}},"bpm":{"type":"integer"}}""");
    }

    [Fact]
    public void APieceKeepsOnlyTheVocabularysWordsAndAUsableTempo()
    {
        var piece = Styled.MusicPieces.Read(JsonNode.Parse("""
            {"genre": "Synthwave", "moods": ["mysterious", "TENSE", "angry", "tense", "dark", "sad"], "instruments": ["synthesizer", "kazoo"],
             "bpm": 96.4, "key": "a minor", "structure": "slow build to a climax", "mood": "epic"}
            """)).ShouldNotBeNull();

        piece.Genre.ShouldBe("synthwave");
        (piece.GenreMinBpm, piece.GenreMaxBpm).ShouldBe((80, 118));
        piece.Moods.ShouldBe(["mysterious", "tense", "dark"], "known words, each once, at most three");
        piece.Instruments.ShouldBe(["synthesizer"]);
        piece.Bpm.ShouldBe(96);
        piece.Key.ShouldBe("A minor");
        piece.Structure.ShouldBe("slow build to a climax");

        var sub = Styled.MusicPieces.Read(JsonNode.Parse("""{"genre": "dark ambient", "bpm": 250}""")).ShouldNotBeNull();
        (sub.GenreMinBpm, sub.GenreMaxBpm).ShouldBe((60, 90), "a subgenre without a range keeps its genre's");
        sub.Bpm.ShouldBeNull("out of range");
        Styled.MusicPieces.Read(JsonNode.Parse("""{"genre": "dubstep", "moods": ["angry"], "bpm": 0, "key": "H major"}""")).ShouldBeNull("nothing usable");
        Styled.MusicPieces.Read(JsonNode.Parse("[1]")).ShouldBeNull();
        Styled.MusicPieces.Read(null).ShouldBeNull();

        var again = Styled.MusicPieces.Read(Styled.MusicPieces.Json(piece)).ShouldNotBeNull("a kept piece reads back the same");
        Styled.MusicPieces.Json(again).ToJsonString().ShouldBe(Styled.MusicPieces.Json(piece).ToJsonString());
        (again.GenreMinBpm, again.GenreMaxBpm).ShouldBe((80, 118));
    }

    [Fact]
    public void ThePlanPromptGetsTheGuideOnlyForGeneratedMusic()
    {
        var style = Styled.Of(new VideoStyle { Name = "S" });
        var prompt = Styled.PlanPrompt;
        var off = prompt.System(prompt.ContextOf(style, false, 1080, 1920));
        var library = prompt.System(prompt.ContextOf(style, true, 1080, 1920));
        var generated = prompt.System(prompt.ContextOf(style, true, 1080, 1920, guide: Guide));

        prompt.System(prompt.ContextOf(style, false, 1080, 1920, guide: Guide)).ShouldBe(off, "music off: no part, the guide is not even kept");
        off.ShouldNotContain("Music:", Case.Sensitive);
        library.ShouldContain("Music: the video has background music from a library. For every scene write \"music\"", Case.Sensitive,
            "library music is told as before, byte for byte");
        library.ShouldNotContain("Music model:", Case.Sensitive);

        // Generated music: the same text but for the source's words, then the guide and the piece's lines right after the scene hints.
        const string hintsEnd = "Keep one style for the whole film.\n";
        generated.ShouldBe(library.Replace("from a library", "made for it by a music model", StringComparison.Ordinal).Replace(hintsEnd, hintsEnd
            + "Music model: Fake Music. GUIDE\n"
            + "Also describe the whole piece once in the top-level \"music\" object, in these words only, fitting the story's feeling (the user's own "
            + "music choices come first; yours fill only what they leave open):\n- \"genre\": ASK\n", StringComparison.Ordinal));

        // A model the app's words cannot describe: the guide alone, nothing to fill.
        prompt.System(prompt.ContextOf(style, true, 1080, 1920, guide: Guide with { Ask = string.Empty, Fields = MusicPromptField.None }))
            .ShouldContain("Music model: Fake Music. GUIDE\nThe scene hints are all it is asked; the model's guide only tells you what it can make.\n");
    }

    [Fact]
    public void ThePlanAnswerHasTheWholePieceOnlyWhenTheGuideAsksIt()
    {
        var prompt = Styled.PlanPrompt;
        var asked = prompt.Schema(music: true, Guide);
        var piece = asked["properties"]!["music"].ShouldNotBeNull();
        piece["properties"]!.ToJsonString().ShouldBe("""{"genre":{"type":"string"},"bpm":{"type":"integer"}}""");
        piece["required"]!.ToJsonString().ShouldBe("""["genre","bpm"]""");
        piece["additionalProperties"]!.GetValue<bool>().ShouldBeFalse();
        asked["required"]!.ToJsonString().ShouldBe("""["scenes","music"]""");

        prompt.Schema(music: true).ToJsonString().ShouldBe(PlanSchema.Of(true).ToJsonString(), "library music: the format as before");
        prompt.Schema(music: false, Guide).ToJsonString().ShouldBe(PlanSchema.Of().ToJsonString());
        prompt.Schema(music: true, Guide with { Fields = MusicPromptField.None }).ToJsonString().ShouldBe(PlanSchema.Of(true).ToJsonString());
    }

    [Fact]
    public void ThePlansTopLevelPieceTravelsOnTheFirstScenesHint()
    {
        var plans = Styled.PlanReader.Read("""
            {"scenes": [
              {"scene": 1, "base": "title"},
              {"scene": 2, "base": "title", "music": {"mood": "epic", "style": "orchestral", "tempo": "fast", "start": true, "end": true, "transition": ""}}
            ],
             "music": {"genre": "cinematic", "moods": ["epic"], "bpm": 0}}
            """);

        var first = plans[0].Plan.Music.ShouldNotBeNull("a hint is made for the piece");
        first.Piece.ShouldNotBeNull().Genre.ShouldBe("cinematic");
        first.Piece!.Moods.ShouldBe(["epic"]);
        first.Piece.Bpm.ShouldBeNull("0 = the genre's usual tempo");
        (first.Mood, first.Start).ShouldBe((string.Empty, false), "the scene itself asked nothing");
        plans[1].Plan.Music.ShouldNotBeNull().Piece.ShouldBeNull();

        Styled.PlanReader.Read("""{"scenes": [{"scene": 1, "base": "title"}]}""")[0].Plan.Music.ShouldBeNull("no piece, no hint");
        Styled.PlanReader.Read("""{"scenes": [{"scene": 1, "base": "title"}], "music": {"genre": "polka"}}""")[0].Plan.Music.ShouldBeNull("nothing usable");
    }

    [Fact]
    public void TheImagePromptCallAsksThePieceAfterTheGuideAndKeepsIt()
    {
        var builder = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces);
        var asked = new ImagePromptExtras([], string.Empty, string.Empty, string.Empty, true, MusicGuide: Guide);

        var user = builder.User("C", ["a ship"], extras: asked);
        user.ShouldContain(". Fit the story's feeling, not only its subject.\nMusic model: Fake Music. GUIDE\nIn \"music\" also describe the whole piece in these "
            + "words only (the user's own music choices come first; yours fill only what they leave open):\n- \"genre\": ASK\n");
        builder.User("C", ["a ship"], extras: asked with { MusicGuide = null }).ShouldNotContain("Music model:", Case.Sensitive, "library music: as before");
        builder.User("C", ["a ship"], extras: asked with { Music = false }).ShouldNotContain("Music model:", Case.Sensitive, "a planned video's music is the plan's");

        builder.Schema(music: true, guide: Guide)["properties"]!["music"]!["required"]!.ToJsonString().ShouldBe("""["mood","style","tempo","genre","bpm"]""");
        builder.Schema(music: true)["properties"]!["music"]!["required"]!.ToJsonString().ShouldBe("""["mood","style","tempo"]""");

        var hint = builder.ReadMusic("""{"prompts": [], "music": {"mood": "dark", "style": "ambient", "tempo": "slow", "genre": "drone", "bpm": 64}}""")
            .ShouldNotBeNull();
        hint.Piece.ShouldNotBeNull().Genre.ShouldBe("drone");
        hint.Piece!.Bpm.ShouldBe(64);
        var kept = builder.ReadMusic(builder.KeepMusic(hint)).ShouldNotBeNull();
        (kept.Mood, kept.Style, kept.Tempo).ShouldBe(("dark", "ambient", "slow"));
        Styled.MusicPieces.Json(kept.Piece.ShouldNotBeNull()).ToJsonString().ShouldBe(Styled.MusicPieces.Json(hint.Piece).ToJsonString(),
            "a retry reuses what the paid call chose");
        builder.ReadMusic("""{"music": {"mood": "", "style": "", "tempo": "", "genre": "cinematic"}}""").ShouldNotBeNull().Piece.ShouldNotBeNull();
    }

    [Fact]
    public void TheContextGivesTheGuideOnlyWhenTheCallChoosesTheMusic()
    {
        var context = Styled.ImageContext;
        var profile = new TMConcept.Core.Profiles.Profile { Name = "P" };
        context.For(profile, [], null, music: true, Guide).MusicGuide.ShouldBe(Guide);
        context.For(profile, [], null, music: false, Guide).MusicGuide.ShouldBeNull();
    }

    [Fact]
    public void TheUsersFormLeadsAndThePieceFillsWhatItLeavesOpen()
    {
        var hints = new List<MusicHint?>
        {
            new() { Mood = "epic", Style = "cinematic", Tempo = "fast" },
            new()
            {
                Piece = new MusicPiece
                {
                    Genre = "synthwave", GenreMinBpm = 80, GenreMaxBpm = 118, Moods = ["mysterious"], Instruments = ["synthesizer"], Key = "A minor",
                    Structure = "slow build to a climax",
                },
            },
        };
        var tempo = Styled.Tempos.Of(ITempoCatalog.DefaultTempo);
        var brief = new VideoMusicBrief(Prompts);

        var empty = brief.Of(new VideoMusic(), hints, tempo);
        var form = empty.Form;
        (form.Prompt, form.Genre, form.GenreMinBpm, form.GenreMaxBpm).ShouldBe((Prompts.BedNote, "synthwave", 80, 118));
        form.Bpm.ShouldBeNull("no tempo asked: the piece's genre gives its usual range");
        form.Moods.ShouldBe(["mysterious"]);
        form.Instruments.ShouldBe(["synthesizer"]);
        (form.Key, form.Structure).ShouldBe(("A minor", "slow build to a climax"));
        empty.Bpm.ShouldBe(132, "the local model's fallback is the hints' tempo");
        empty.Theme.ShouldBe("synthwave mysterious");

        var timed = brief.Of(new VideoMusic(), [hints[0], new MusicHint { Piece = new MusicPiece { Bpm = 96 } }], tempo);
        (timed.Form.Bpm, timed.Bpm, timed.Form.Genre).ShouldBe((96, 96, "cinematic"));
        timed.Form.Moods.ShouldBe(["epic"], "no moods in the piece: the hints' mood");

        // The user's words say the sound: only the moods and the tempo are filled.
        var worded = brief.Of(new VideoMusic { Form = new MusicPromptForm { Prompt = "an Ottoman march" } }, hints, tempo).Form;
        (worded.Prompt, worded.Genre, worded.Key, worded.Structure).ShouldBe(("an Ottoman march", string.Empty, string.Empty, string.Empty));
        worded.Instruments.ShouldBeEmpty();
        worded.Moods.ShouldBe(["mysterious"]);

        // The user's genre stays; the open instruments are filled; the user's moods and tempo lead.
        var chosen = brief.Of(new VideoMusic { Form = new MusicPromptForm { Genre = "folk", GenreMinBpm = 80, GenreMaxBpm = 120, Moods = ["calm"] } }, hints, tempo);
        (chosen.Form.Genre, chosen.Form.GenreMinBpm, chosen.Form.Bpm).ShouldBe(("folk", 80, (int?)null));
        chosen.Form.Moods.ShouldBe(["calm"]);
        chosen.Form.Instruments.ShouldBe(["synthesizer"]);
        chosen.Theme.ShouldBe("folk calm");
        brief.Of(new VideoMusic { Form = new MusicPromptForm { Bpm = 70 } }, hints, tempo).Form.Bpm.ShouldBe(70);
    }

    [Fact]
    public void WithoutAPieceTheBriefIsAsBefore()
    {
        var hints = new List<MusicHint?> { new() { Mood = "epic", Style = "cinematic", Tempo = "fast" } };
        var ask = new VideoMusicBrief(Prompts).Of(new VideoMusic(), hints, Styled.Tempos.Of(ITempoCatalog.DefaultTempo));
        (ask.Form.Genre, ask.Form.Bpm, ask.Bpm, ask.Theme).ShouldBe(("cinematic", 132, 132, "epic cinematic"));
        ask.Form.Moods.ShouldBe(["epic"]);
        ask.Form.Instruments.ShouldBeEmpty();
        (ask.Form.Key, ask.Form.Structure).ShouldBe((string.Empty, string.Empty));
    }

    [Fact]
    public async Task TheScenePlannerSendsTheGuideAndThePieceSurvivesTheCleaning()
    {
        // Review of music 4: the plan call as the app makes it (the scene planner with a fake model): the sent system text carries the guide and
        // what to write, the sent schema a required top-level "music", and the read piece is still on the first scene after the reader's cleaning.
        var chat = Answering(withPiece: true);
        var input = Input(2, 12, 1080, 1920);
        await Planner(chat).PlanAsync(Request(input, 12) with { MusicHints = true, MusicGuide = Guide }, Steps(), CancellationToken.None);

        chat.Requests.ShouldNotBeEmpty();
        foreach (var sent in chat.Requests)
        {
            sent.System.ShouldContain("Music: the video has background music made for it by a music model.");
            sent.System.ShouldContain(Guide.Text + "Also describe the whole piece once in the top-level \"music\" object");
            sent.System.ShouldContain(Guide.Ask);
            var schema = sent.Schema.ShouldNotBeNull();
            schema["required"]!.ToJsonString().ShouldBe("""["scenes","music"]""");
            schema["properties"]!["music"]!["properties"]!.ToJsonString().ShouldBe("""{"genre":{"type":"string"},"bpm":{"type":"integer"}}""");
        }

        var piece = input.Scenes[0].Plan.ShouldNotBeNull().Music.ShouldNotBeNull().Piece.ShouldNotBeNull("the piece is on the first scene after the cleaning");
        (piece.Genre, piece.Bpm).ShouldBe(("cinematic", (int?)90));
        input.Scenes[1].Plan.ShouldNotBeNull().Music.ShouldNotBeNull().Piece.ShouldBeNull("the whole piece is written once");

        // Library music (hints, no guide): the call is as before, nothing is asked or read beyond the scene hints.
        var library = Answering(withPiece: true);
        var plain = Input(2, 12, 1080, 1920);
        await Planner(library).PlanAsync(Request(plain, 12) with { MusicHints = true }, Steps(), CancellationToken.None);
        library.Requests[0].System.ShouldContain("Music: the video has background music from a library.");
        library.Requests[0].System.ShouldNotContain("Music model:", Case.Sensitive);
        library.Requests[0].Schema.ShouldNotBeNull()["required"]!.ToJsonString().ShouldBe("""["scenes"]""");
    }

    [Fact]
    public async Task ALongVideosPartsAllCarryTheGuideAndThePieceSurvivesTheJoin()
    {
        // A long video is planned in parts with one cached system text: every part's call has the guide and the piece's object; the first
        // part's piece is on the video's first scene after the parts are joined (the music step takes the first it finds).
        var chat = Answering(withPiece: true);
        var input = Input(30, 400, 1920, 1080);
        var (missing, _) = await Planner(chat).DraftAsync(Request(input, 400) with { MusicHints = true, MusicGuide = Guide }, Steps(), CancellationToken.None);

        missing.ShouldBe(0);
        chat.Requests.Select(r => r.User).Count(u => u.Contains(" of 3: these are scenes", StringComparison.Ordinal)).ShouldBeGreaterThanOrEqualTo(3);
        chat.Requests.Select(r => r.System).Distinct().ShouldHaveSingleItem().ShouldContain(Guide.Text + "Also describe the whole piece once");
        chat.Requests.ShouldAllBe(r => r.Schema != null && r.Schema["required"]!.ToJsonString() == """["scenes","music"]""");
        input.Scenes[0].Plan.ShouldNotBeNull().Music.ShouldNotBeNull().Piece.ShouldNotBeNull().Genre.ShouldBe("cinematic");
        input.Scenes[10].Plan.ShouldNotBeNull().Music.ShouldNotBeNull().Piece.ShouldNotBeNull("each part's answer carries its own piece");
        input.Scenes.Select(s => s.Plan!.Music?.Piece).First(p => p is not null).ShouldNotBeNull().Bpm.ShouldBe(90);
    }

    /// <summary>A fake code model answering every plan call (a repair too) with title plans of the asked scene count, each with a scene hint.</summary>
    private static FakeChat Answering(bool withPiece)
    {
        var chat = new FakeChat();
        for (var i = 0; i < 8; i++)
        {
            chat.Answer(r => new ChatResponse(ScenePlans(SceneCount(r.User), withPiece), new ChatUsage(100, 0, 0, 100), null, "end_turn", "r"));
        }

        return chat;
    }

    private static string ScenePlans(int count, bool withPiece) =>
        "{\"scenes\":[" + string.Join(",", Enumerable.Range(1, count).Select(n =>
            $$$"""{"scene":{{{n}}},"base":"title","title":"Part {{{n}}}","region":[],"nodes":[],"links":[],"anchors":[],"beats":[],"music":{"mood":"epic","style":"cinematic","tempo":"fast","start":{{{(n == 1 ? "true" : "false")}}},"end":{{{(n == count ? "true" : "false")}}},"transition":""}}""")) + "]"
        + (withPiece ? """, "music": {"genre": "cinematic", "bpm": 90}""" : string.Empty) + "}";

    private static int SceneCount(string user) => int.Parse(SceneCountLine().Match(user).Groups["n"].Value, System.Globalization.CultureInfo.InvariantCulture);

    private static ScenePlanner Planner(FakeChat chat) =>
        new(chat, new CostCalculator(), Styled.PlanPrompt, Styled.PlanReader, Styled.Transitions, Styled.JsonRetry, NullLogger<ScenePlanner>.Instance);

    private static VideoStepProgress Steps() => new([(VideoStepKind.Code, 1)], null);

    private static RenderInput Input(int scenes, double seconds, int width, int height)
    {
        var each = seconds / scenes;
        return new RenderInput
        {
            Width = width, Height = height, DurationSeconds = seconds, Language = "en", Title = "The long siege",
            Scenes = [.. Enumerable.Range(1, scenes).Select(n => new RenderScene
            {
                Number = n, StartSeconds = (n - 1) * each, DurationSeconds = each, Visual = "the walls " + n, Caption = "The walls held for another year.",
            })],
        };
    }

    private static PlanRequest Request(RenderInput input, int target) => new(
        new ResolvedModel(new CatalogModel { Provider = "anthropic", Id = "test-model" }, new ApiKey { Secret = "fake-test-key-guide-0123" }, string.Empty),
        null, input, null, [], [], Path.GetTempPath(), Guid.NewGuid(), MusicGuide: null, TargetSeconds: target);

    [GeneratedRegex(@"(?<n>\d+) scenes, language", RegexOptions.CultureInvariant)]
    private static partial Regex SceneCountLine();
}
