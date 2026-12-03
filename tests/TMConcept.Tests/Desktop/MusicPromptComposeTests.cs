using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Speech.Music;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Music 2 (3 Dec 2026; TODO "Müzik üretimi detaylı istem" (1), report <c>concept-sahne-muzik-plani</c> §5): every music model of the catalog,
/// as the app's generators give it, composes the form into what it really reads: a field it does not declare never reaches it (and the form
/// hides it), the negative prompt only for a model that takes one (its recommended one when empty, the themes to leave out added), the words
/// only for a model that sings them with its own tags, the tempo in the text or in a field of its own, the model's layout (a description, a
/// tag list). Nothing runs; no request.
/// </summary>
public sealed class MusicPromptComposeTests
{
    /// <summary>The words' reader (the container's is the same class; review of music 2: passed in, never the model's own).</summary>
    private static readonly MusicLyricsReader Reader = new();

    /// <summary>A form with a marker word in every field (so the composed text shows which fields went in).</summary>
    private static readonly MusicPromptForm Everything = new()
    {
        Prompt = "PROMPTWORD",
        Negative = "NEGWORD",
        FocusThemes = ["THEMEWORD"],
        ExcludedThemes = ["EXCLWORD"],
        Genre = "GENREWORD",
        Subgenre = "SUBWORD",
        Moods = ["MOODWORD"],
        Instruments = ["INSTRWORD"],
        Bpm = 123,
        Key = "KEYWORD",
        Vocal = "VOCALWORD",
        Structure = "STRUCTWORD",
        Instrumental = false,
        Lyrics = "LYRICWORD",
        LyricsLanguage = "tr",
    };

    [Fact]
    public void EveryModelSendsOnlyTheFieldsItDeclares()
    {
        using var app = new DesktopHarness();
        var checkedModels = 0;
        foreach (var (key, model) in Models(app))
        {
            var fields = model.Abilities.Fields;
            var sent = model.Compose(Everything, MusicTagNames.None, 0, Reader);
            var text = sent.Text;
            text.ShouldContain("PROMPTWORD", Case.Sensitive, key + ": the user's own words always go");
            Has(text, "GENREWORD").ShouldBe(fields.HasFlag(MusicPromptField.Genre), key + ": genre");
            Has(text, "SUBWORD").ShouldBe(fields.HasFlag(MusicPromptField.Genre), key + ": subgenre");
            Has(text, "MOODWORD").ShouldBe(fields.HasFlag(MusicPromptField.Mood), key + ": mood");
            Has(text, "INSTRWORD").ShouldBe(fields.HasFlag(MusicPromptField.Instruments), key + ": instruments");
            Has(text, "THEMEWORD").ShouldBe(fields.HasFlag(MusicPromptField.Themes), key + ": themes");
            Has(text, "KEYWORD").ShouldBe(fields.HasFlag(MusicPromptField.Key), key + ": key");
            Has(text, "STRUCTWORD").ShouldBe(fields.HasFlag(MusicPromptField.Structure), key + ": structure");
            (Has(text, "123") || sent.Bpm == 123).ShouldBe(fields.HasFlag(MusicPromptField.Tempo), key + ": tempo, in the text or its own field");
            (Has(text, "123") && sent.Bpm == 123).ShouldBeFalse(key + ": the tempo goes one way");
            Has(text, "VOCALWORD").ShouldBe(fields.HasFlag(MusicPromptField.Vocal) && sent.Sung, key + ": the voice only for a sung piece");

            // The themes to leave out: in the negative prompt of a model that has one, otherwise said in the text, or not at all.
            var excluded = fields.HasFlag(MusicPromptField.Exclusions);
            Has(sent.Negative, "EXCLWORD").ShouldBe(excluded && model.Abilities.NegativePrompt, key);
            Has(text, "no EXCLWORD").ShouldBe(excluded && !model.Abilities.NegativePrompt, key);
            Has(text, "EXCLWORD").ShouldBe(excluded && !model.Abilities.NegativePrompt, key);

            // The negative prompt only for a model that takes one.
            Has(sent.Negative, "NEGWORD").ShouldBe(model.Abilities.NegativePrompt, key + ": negative prompt");
            Has(text, "NEGWORD").ShouldBeFalse(key + ": never in the text");

            // The words only for a model that sings; in its own field or inside the prompt.
            sent.Sung.ShouldBe(model.Abilities.Lyrics, key + ": sung only by a model that sings");
            Has(sent.Lyrics, "LYRICWORD").ShouldBe(model.Abilities.Lyrics, key + ": words");
            Has(text, "LYRICWORD").ShouldBe(model.Abilities.Lyrics && sent.LyricsInText, key + ": words inside the prompt only for a model that reads them there");
            (sent.Sung && Has(text, MusicPromptStyleBase.InstrumentalNote)).ShouldBeFalse(key + ": a sung piece is not asked to be instrumental");
            checkedModels++;
        }

        checkedModels.ShouldBeGreaterThan(30);
    }

    [Fact]
    public void AnInstrumentalPieceAsksForNoVocalsAndSendsNoWords()
    {
        using var app = new DesktopHarness();
        foreach (var (key, model) in Models(app))
        {
            var sent = model.Compose(Everything with { Instrumental = true }, MusicTagNames.None, 0, Reader);
            sent.Sung.ShouldBeFalse(key);
            sent.Lyrics.ShouldBeEmpty(key);
            Has(sent.Text, "LYRICWORD").ShouldBeFalse(key);
            Has(sent.Text, "VOCALWORD").ShouldBeFalse(key + ": no voice for an instrumental piece");
        }
    }

    [Fact]
    public void AFormThatDescribesNothingTheModelReadsSendsNothing()
    {
        using var app = new DesktopHarness();
        var form = new MusicPromptForm { FocusThemes = ["desert night"], Key = "A minor" };

        Model(app, "songgeneration-base-new").Compose(form, MusicTagNames.None, 0, Reader).ShouldBe(MusicPrompt.Nothing, "SongGeneration reads neither themes nor a key");
        Model(app, "musicgen-small").Compose(form, MusicTagNames.None, 0, Reader).Text.ShouldBe("evoking desert night, in A minor, " + MusicPromptStyleBase.InstrumentalNote);
        Model(app, "audioldm2-large").Compose(new MusicPromptForm { Bpm = 90 }, MusicTagNames.None, 0, Reader)
            .ShouldBe(MusicPrompt.Nothing, "a tempo alone describes nothing: no instrumental note or negative prompt goes alone");
    }

    [Fact]
    public void AudioLdm2TakesTheNegativePromptWithItsRecommendedTextAndMusicGenHasNone()
    {
        using var app = new DesktopHarness();
        var audioLdm = Model(app, "audioldm2-large");
        audioLdm.Abilities.NegativePrompt.ShouldBeTrue();

        var form = new MusicPromptForm { Prompt = "calm sea", ExcludedThemes = ["drums", "vocals"] };
        var sent = audioLdm.Compose(form, MusicTagNames.None, 0, Reader);
        sent.Negative.ShouldBe("Low quality., drums, vocals", "empty: the documentation's text, with the themes to leave out");
        sent.Text.ShouldBe("calm sea, " + MusicPromptStyleBase.InstrumentalNote);
        audioLdm.Compose(form with { Negative = "noise" }, MusicTagNames.None, 0, Reader).Negative.ShouldBe("noise, drums, vocals");

        var musicGen = Model(app, "musicgen-small");
        musicGen.Abilities.NegativePrompt.ShouldBeFalse();
        musicGen.Abilities.Fields.HasFlag(MusicPromptField.Exclusions).ShouldBeFalse("MusicGen has no negative prompt: the field is not offered");
        musicGen.Compose(form, MusicTagNames.None, 0, Reader).Negative.ShouldBeEmpty();
    }

    [Fact]
    public void ADescriptionSaysTheFieldsInOrderAndAnEmptyTempoAsksForTheGenresRange()
    {
        using var app = new DesktopHarness();
        var musicGen = Model(app, "musicgen-small");
        var form = new MusicPromptForm
        {
            Prompt = "antik Mısır'da disko",
            Genre = "electronic",
            Subgenre = "techno",
            Moods = ["mysterious"],
            Instruments = ["darbuka", "synthesizer"],
            GenreMinBpm = 125,
            GenreMaxBpm = 140,
            Key = "A minor",
        };

        musicGen.Compose(form, MusicTagNames.None, 0, Reader).Text.ShouldBe(
            "antik Mısır'da disko, electronic, techno, mysterious, with darbuka and synthesizer, 125-140 BPM, in A minor, instrumental only, no vocals, no singing");
        musicGen.Compose(form with { Bpm = 128 }, MusicTagNames.None, 0, Reader).Text.ShouldContain("about 128 BPM", Case.Sensitive, "an asked tempo wins over the range");
        Model(app, "ace-step-1.5").Compose(form, MusicTagNames.None, 0, Reader).Bpm.ShouldBe(132, "ACE-Step's plan takes one number: the middle of the range");
    }

    [Fact]
    public void AceStepSingsTurkishWordsWithItsOwnTagsAndTheirLanguage()
    {
        using var app = new DesktopHarness();
        var ace = Model(app, "ace-step-1.5");
        var names = new MusicTagNames([new KeyValuePair<string, IReadOnlyList<string>>("chorus", ["koro"]), new KeyValuePair<string, IReadOnlyList<string>>("rising", ["yükselerek"])]);
        var form = new MusicPromptForm { Prompt = "anatolian rock", Instrumental = false, Lyrics = "[koro]\nDağlar dağlar\n[yükselerek]\nhey", LyricsLanguage = "tr" };

        var sent = ace.Compose(form, names, 0, Reader);

        sent.Sung.ShouldBeTrue();
        sent.Lyrics.ShouldBe("[Chorus]\nDağlar dağlar\n[building energy]\nhey");
        sent.LyricsLanguage.ShouldBe("tr");
        sent.LyricsInText.ShouldBeFalse("rakkase's plan has a field of its own");
        sent.Text.ShouldNotContain("Dağlar");

        // rakkase's plan: the words and their language for a vocal part, none for an instrumental one.
        var request = new MusicGenerationRequest(new ResolvedModel(Catalog(app, "ace-step-1.5"), new TMConcept.Core.Keys.ApiKey(), string.Empty), sent.Text, 60, sent.Bpm,
            !sent.Sung, "out", 7, sent.Lyrics) { LyricsLanguage = sent.LyricsLanguage };
        var part = Part(request, ace);
        part["lyrics"]!.GetValue<string>().ShouldBe(sent.Lyrics);
        part["vocal_language"]!.GetValue<string>().ShouldBe("tr");
        var plain = Part(request with { Instrumental = true, Lyrics = string.Empty }, ace);
        plain.ContainsKey("lyrics").ShouldBeFalse();
        plain.ContainsKey("vocal_language").ShouldBeFalse();
        Part(request with { LyricsLanguage = string.Empty }, ace)["vocal_language"]!.GetValue<string>().ShouldBe(RakkasePlanRules.UnknownLanguage);
    }

    [Fact]
    public void SongGenerationGetsTagsAndOnlyTheTagsOfItsReadme()
    {
        using var app = new DesktopHarness();
        var song = Model(app, "songgeneration-base-new");
        var form = new MusicPromptForm
        {
            Prompt = "warm",
            Genre = "synth-pop",
            Moods = ["sweet"],
            Instruments = ["synthesizer", "drum machine"],
            Vocal = "female",
            Instrumental = false,
            Lyrics = "[koro]\nla la\n[yükselerek]\nhey",
            LyricsLanguage = "tr",
        };
        var names = new MusicTagNames([new KeyValuePair<string, IReadOnlyList<string>>("chorus", ["koro"])]);

        var sent = song.Compose(form, names, 0, Reader);

        // Review of music 2: the README's gender words, not the form's "female vocal" (its voices are its own).
        song.Abilities.Vocals.Select(v => v.Word).ShouldBe(["female", "male"]);
        sent.Text.ShouldBe("warm, female, synth-pop, sweet, synthesizer, drum machine.");
        sent.Lyrics.ShouldBe("[chorus]\nla la\n\nhey", "an unknown tag is not sent to a fixed list (its line is left empty)");
        sent.LyricsLanguage.ShouldBe("zh", "base-new sings Chinese and English, not Turkish: its first language is asked");
        song.Abilities.LyricLanguages.ShouldBe(["zh", "en"]);
    }

    [Fact]
    public void LyriaReadsTheWordsInItsPromptAndWritesItsOwnWhenThereAreNone()
    {
        using var app = new DesktopHarness();
        var lyria = Model(app, "lyria-3.5", "google");
        var withWords = lyria.Compose(new MusicPromptForm { Prompt = "folk ballad", Instrumental = false, Lyrics = "[Verse]\nla", LyricsLanguage = "tr" }, MusicTagNames.None, 0, Reader);
        withWords.LyricsInText.ShouldBeTrue();
        withWords.Text.ShouldBe("folk ballad, with the following lyrics:\n[Verse]\nla", "the guide's layout (review of music 2: not a \"Lyrics:\" line)");
        withWords.Lyrics.ShouldBe("[Verse]\nla", "kept for the plan: sung once, one piece");

        var ownWords = lyria.Compose(new MusicPromptForm { Prompt = "folk ballad", Instrumental = false, LyricsLanguage = "tr" }, MusicTagNames.None, 0, Reader);
        ownWords.Sung.ShouldBeTrue("Lyria writes its own words");
        ownWords.Text.ShouldBe("folk ballad, lyrics in Turkish");
        lyria.Compose(new MusicPromptForm { Prompt = "folk ballad" }, MusicTagNames.None, 0, Reader).Text.ShouldBe("folk ballad, " + MusicPromptStyleBase.InstrumentalNote);
    }

    [Fact]
    public void TheProducerPlansAPieceAnOnlineModelWritesTheWordsOfAsOnePiece()
    {
        using var app = new DesktopHarness();
        var clip = Catalog(app, "lyria-3-clip-preview", "google");
        var producer = app.Get<IMusicProducer>();
        var lyria = producer.Model(clip).ShouldNotBeNull();
        var sent = lyria.Compose(new MusicPromptForm { Prompt = "pop", Instrumental = false }, MusicTagNames.None, 0, Reader);
        sent.Sung.ShouldBeTrue();
        producer.Estimate(clip, 60, sent.Sung).Pieces.ShouldBe(1, "a sung piece is never joined from different songs");
        producer.Estimate(clip, 60, sung: false).Pieces.ShouldBe(3, "instrumental: 30 s clips joined by cross-fades");
    }

    [Fact]
    public void AVideosMusicOfAModelThatWritesItsOwnWordsIsPlannedAsItIsMade()
    {
        // Review of music 2: "sung" is one rule (IMusicProducer.Sung): a video's music carries no words, yet Lyria sings its own when the music
        // is not instrumental, and the producer makes one piece; the video's estimate had planned three joined clips.
        using var app = new DesktopHarness();
        var clip = Catalog(app, "lyria-3-clip-preview", "google");
        var producer = app.Get<IMusicProducer>();
        producer.Sung(clip, instrumental: false, string.Empty).ShouldBeTrue("Lyria writes its own words");
        producer.Sung(clip, instrumental: true, string.Empty).ShouldBeFalse();
        producer.Sung(Catalog(app, "musicgen-small"), instrumental: false, "la").ShouldBeFalse("MusicGen sings nothing");

        // Music 3: one generated source; "without words" is the profile's prompt form's.
        var generated = app.Get<IMusicSourceCatalog>().Find(TMConcept.Core.Styles.MusicSource.Generate).ShouldNotBeNull();
        var key = ModelBase.KeyOf(clip);
        var sung = generated.EstimateUsd(new TMConcept.Core.Styles.VideoMusic
        {
            Source = TMConcept.Core.Styles.MusicSource.Generate, Generator = key, Form = new MusicPromptForm { Instrumental = false },
        }, 60);
        var instrumental = generated.EstimateUsd(new TMConcept.Core.Styles.VideoMusic
        {
            Source = TMConcept.Core.Styles.MusicSource.Generate, Generator = key, Form = new MusicPromptForm { Instrumental = true },
        }, 60);
        sung.ShouldBeGreaterThan(0);
        sung.ShouldBe(producer.Estimate(clip, 60, sung: true).Usd, "one clip, as the producer makes it");
        instrumental.ShouldBe(sung * 3, "three clips joined");
    }

    [Fact]
    public void LyriaTakesTheGuidesTagsAndLayoutAndLyria35IsAskedItsLength()
    {
        // Review of music 2 (aistudio.google.com's music generation page, read again on 3 Dec 2026): the tags the page names are [Verse],
        // [Chorus] and [Bridge] (Intro/Outro are only labels of its timestamp example); a numbered verse passes; Lyria 3.5's length is asked in
        // the prompt ("create a 2-minute song"), the clip's never.
        using var app = new DesktopHarness();
        var song = Model(app, "lyria-3.5", "google");
        song.Abilities.LyricTags.Select(t => t.Written).ShouldBe(["[Verse]", "[Chorus]", "[Bridge]"]);
        var tokens = Reader.Read("[Intro]\nla\n[Verse 2]\nle", song.Abilities, MusicTagNames.None);
        tokens.Single(t => t.Text == "[Intro]").Kind.ShouldBe(MusicLyricTokenKind.Unknown, "not one of the page's tags: flagged, sent as written");
        tokens.Single(t => t.Text == "[Verse 2]").Kind.ShouldBe(MusicLyricTokenKind.Tag);

        var words = new MusicPromptForm { Prompt = "folk ballad", Instrumental = false, Lyrics = "[Verse]\nla" };
        song.Compose(words, MusicTagNames.None, 120, Reader).Text.ShouldBe("folk ballad, a 120-second song, with the following lyrics:\n[Verse]\nla");
        song.Compose(new MusicPromptForm { Prompt = "folk ballad" }, MusicTagNames.None, 60, Reader).Text
            .ShouldBe("folk ballad, a 60-second piece, " + MusicPromptStyleBase.InstrumentalNote);
        song.Compose(words, MusicTagNames.None, 0, Reader).Text.ShouldNotContain("second", Case.Sensitive, "no length known: none said");

        Model(app, "lyria-3-clip-preview", "google").Compose(words, MusicTagNames.None, 30, Reader).Text.ShouldNotContain("30", Case.Sensitive, "the clip is always 30 s");
        Model(app, "musicgen-small").Compose(new MusicPromptForm { Prompt = "calm" }, MusicTagNames.None, 30, Reader).Text
            .ShouldBe("calm, " + MusicPromptStyleBase.InstrumentalNote, "MusicGen's length is its own argument");
    }

    private static JsonObject Part(MusicGenerationRequest request, IMusicModel model) =>
        JsonNode.Parse(RakkaseMusicGenerator.Plan(request, new MusicPromptBuilder(), model))!["parcalar"]!.AsArray().ShouldHaveSingleItem()!.AsObject();

    private static bool Has(string text, string word) => text.Contains(word, StringComparison.Ordinal);

    private static CatalogModel Catalog(DesktopHarness app, string id, string provider = ModelProviders.Local) =>
        app.Get<IModelCatalog>().Find(provider, id).ShouldNotBeNull(id);

    private static IMusicModel Model(DesktopHarness app, string id, string provider = ModelProviders.Local) =>
        app.Get<IMusicGenerators>().For(Catalog(app, id, provider)).ShouldNotBeNull(id).Model(Catalog(app, id, provider));

    private static IEnumerable<(string Key, IMusicModel Model)> Models(DesktopHarness app)
    {
        var generators = app.Services.GetServices<IAudioGenerator>().ToList();
        foreach (var entry in app.Get<IModelCatalog>().All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music)))
        {
            yield return (ModelBase.KeyOf(entry), generators.Single(g => g.Handles(entry, AudioKind.Music)).Model(entry));
        }
    }
}
