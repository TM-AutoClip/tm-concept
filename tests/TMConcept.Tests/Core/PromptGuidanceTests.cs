using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.ContentKinds;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.PromptStyles;
using TMConcept.Core.Speech;
using TMConcept.Core.Templates;
using TMConcept.Providers.Speech;

namespace TMConcept.Tests.Core;

/// <summary>
/// 0.1.72 (report "concept-konu-istem-yatay" §4): the content kind and the small model mode reach the topic, concept, plan and image prompts and
/// the voice instructions through one provider; every concept prompt has a version.
/// </summary>
public sealed partial class PromptGuidanceTests
{
    private static Profile Profile(string language, string kind = "", string text = "A thousand years of Byzantium.\nTone: calm, never sensational.") => new()
    {
        Name = "Chronicles",
        ContentLanguage = language,
        Format = VideoFormat.Vertical,
        TargetSeconds = 60,
        ConceptText = text,
        ContentKind = kind,
    };

    private static CatalogModel Model(string provider, string id) => new() { Provider = provider, Id = id };

    private static PromptGuide Guide(Profile profile, CatalogModel? model, PromptPart part, string language) =>
        Styled.Guidance.For(profile, model, part, language);

    [Fact]
    public void EveryKindHasItsLinesForEveryPrompt()
    {
        Styled.ContentKinds.All[0].Id.ShouldBe(ContentKindIds.Inferred, "the kind taken from the channel content is the first and the default");
        Styled.ContentKinds.All.Select(k => k.Id).ShouldBeUnique();
        foreach (var kind in Styled.ContentKinds.All)
        {
            foreach (var part in Enum.GetValues<PromptPart>())
            {
                if (part == PromptPart.Look && kind.Id == ContentKindIds.Inferred)
                {
                    // The kind taken from the channel content suggests no look: the image step chooses it from the channel itself.
                    continue;
                }

                kind.Fragment(part, ContentLanguages.English).ShouldNotBeNullOrWhiteSpace($"{kind.Id} has no English {part} line");
            }

            kind.Fragment(PromptPart.Topics, ContentLanguages.Turkish).ShouldNotBe(kind.Fragment(PromptPart.Topics, ContentLanguages.English),
                $"{kind.Id} has Turkish topic lines");
            kind.Fragment(PromptPart.Concept, ContentLanguages.Turkish).ShouldNotBe(kind.Fragment(PromptPart.Concept, ContentLanguages.English),
                $"{kind.Id} has Turkish concept lines");
            kind.Fragment(PromptPart.Plan, ContentLanguages.Turkish).ShouldBe(kind.Fragment(PromptPart.Plan, ContentLanguages.English), "the plan is English");
            kind.Fragment(PromptPart.Concept, ContentLanguages.Turkish).ShouldNotContain("â");
        }
    }

    [Theory]
    [InlineData("", ContentKindIds.Inferred)]
    [InlineData("history", ContentKindIds.History)]
    [InlineData("removed-kind", ContentKindIds.Inferred)]
    [InlineData(null, ContentKindIds.Inferred)]
    public void AStoredIdReadsAsItsKindAndAnUnknownOneAsTheInferredKind(string? id, string expected) =>
        Styled.ContentKinds.Of(id).Id.ShouldBe(expected);

    [Theory]
    [InlineData("app-ollama", "gemma3:4b", "small")]
    [InlineData("endpoint:lemonade", "Qwen2.5-7B-Instruct-GGUF", "small")]
    [InlineData("endpoint:lemonade", "gemma-3n-e4b", "small")]
    [InlineData("app-ollama", "qwen3:32b", "full")]
    [InlineData("endpoint:llama", "qwen3-30b-a3b", "full")]
    [InlineData("endpoint:llama", "phi4-mini", "small")]
    [InlineData("endpoint:llama", "my-own-model", "full")]
    [InlineData("endpoint:llama", "dolphin-mixtral", "full")]
    [InlineData("app-ollama", "dolphin-mixtral:8x22b", "full")]
    [InlineData("app-ollama", "mixtral:8x7b", "full")]
    [InlineData("app-ollama", "phi3:mini", "small")]
    [InlineData("endpoint:llama", "microsoft/phi-4", "small")]
    [InlineData("openai", "gpt-5-mini", "full")]
    [InlineData("anthropic", "claude-haiku-4-5", "full")]
    public void ThePromptModeFollowsTheModelFamily(string provider, string id, string mode) =>
        Styled.PromptStyles.For(Model(provider, id)).Key.ShouldBe(mode);

    [Fact]
    public void NoModelAndTheSmallModeAskForTheirCallSizes()
    {
        Styled.PromptStyles.For(null).Key.ShouldBe("full");
        new SmallModelPromptStyle().MaxConceptsPerCall.ShouldBeInRange(3, 5, "the report's 3–5 concepts per group");
        new FullPromptStyle().MaxConceptsPerCall.ShouldBe(ConceptLimits.BatchSize);
    }

    [Fact]
    public void TheHistoryLinesLiveInTheHistoryKindOnly()
    {
        var history = Profile(ContentLanguages.English, ContentKindIds.History);
        var science = Profile(ContentLanguages.English, ContentKindIds.Science);
        var historyPrompt = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(history, PromptMemory.Empty, string.Empty, 5,
            Guide: Guide(history, null, PromptPart.Concept, ContentLanguages.English)));
        var sciencePrompt = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(science, PromptMemory.Empty, string.Empty, 5,
            Guide: Guide(science, null, PromptPart.Concept, ContentLanguages.English)));

        historyPrompt.System.ShouldContain("CONTENT TYPE (what fits this channel's kind):\n- Accuracy: separate legend from documented fact");
        historyPrompt.System.ShouldContain("caravans and riders moving on a map");
        sciencePrompt.System.ShouldNotContain("legend");
        sciencePrompt.System.ShouldNotContain("silhouette");
        sciencePrompt.System.ShouldContain("say how sure science is");
        sciencePrompt.System.ShouldContain("follow the accuracy rule of the CONTENT TYPE");
        historyPrompt.Version.ShouldBe("concepts@4/history/full");
        sciencePrompt.Version.ShouldBe("concepts@4/science/full");
        historyPrompt.System.IndexOf("CONTENT TYPE", StringComparison.Ordinal).ShouldBeLessThan(historyPrompt.System.Length, "the kind is in the cached part");
    }

    [Fact]
    public void AnEmptyKindLetsTheModelTakeItFromTheChannelContent()
    {
        var profile = Profile(ContentLanguages.Turkish);
        var prompt = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(profile, PromptMemory.Empty, string.Empty, 5,
            Guide: Guide(profile, null, PromptPart.Concept, ContentLanguages.Turkish)));

        prompt.System.ShouldContain("İÇERİK TÜRÜ (bu kanalın türüne uyanlar):\n- Doğruluk: kanalın türünü KANALIN İÇERİĞİ'nden çıkar");
        prompt.Version.ShouldBe("concepts@4/auto/full");
        Placeholder().IsMatch(prompt.System + prompt.User).ShouldBeFalse();
    }

    [Fact]
    public void ASmallLocalModelGetsTheShortPromptWithOneExampleAndAChecklist()
    {
        var profile = Profile(ContentLanguages.English, ContentKindIds.Nature);
        var guide = Guide(profile, Model("app-ollama", "gemma3:4b"), PromptPart.Concept, ContentLanguages.English);
        var prompt = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(profile, PromptMemory.Empty, string.Empty, 4, Topics: ["Octopus camouflage"], Guide: guide));

        prompt.Version.ShouldBe("concepts-small@4/nature/small");
        prompt.System.ShouldContain("EXAMPLE of the answer format");
        prompt.System.ShouldContain("no made-up animal behaviour");
        prompt.User.ShouldContain("CHECK before you answer: exactly 4 concepts");
        prompt.User.ShouldContain("1. «Octopus camouflage»");
        prompt.System.Length.ShouldBeLessThan(new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(profile, PromptMemory.Empty, string.Empty, 4,
            Guide: Guide(profile, null, PromptPart.Concept, ContentLanguages.English))).System.Length, "the small rule list is shorter");
        Placeholder().IsMatch(prompt.System + prompt.User).ShouldBeFalse();

        var turkish = Profile(ContentLanguages.Turkish, ContentKindIds.Nature);
        var small = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(turkish, PromptMemory.Empty, string.Empty, 4,
            Guide: Guide(turkish, Model("app-ollama", "gemma3:4b"), PromptPart.Concept, ContentLanguages.Turkish)));
        small.User.ShouldContain("Cevaplamadan önce DENETLE: tam 4 konsept");
        Placeholder().IsMatch(small.System + small.User).ShouldBeFalse();
    }

    [Fact]
    public void APromptWithoutASmallFileUsesTheFullOne()
    {
        var profile = Profile(ContentLanguages.English, ContentKindIds.History);
        var guide = Guide(profile, Model("app-ollama", "gemma3:4b"), PromptPart.Concept, ContentLanguages.English);
        var edit = new ConceptPromptBuilder(Styled.JobShape).BuildEdit(new ConceptEditPromptInput(profile, "t", "s", "[on screen: a map]\nText.", "shorter", guide));

        edit.Version.ShouldBe("concept-edit@3/history/small");
        edit.System.ShouldContain("separate legend from documented fact");
        Placeholder().IsMatch(edit.System + edit.User).ShouldBeFalse();
    }

    [Fact]
    public void TheTopicPromptGetsTheKindsTopicLines()
    {
        var profile = Profile(ContentLanguages.English, ContentKindIds.Mystery);
        var full = new ConceptPromptBuilder(Styled.JobShape).BuildTopics(new TopicPromptInput(profile, ContentLanguages.English, string.Empty, PromptMemory.Empty, [], 10,
            Guide(profile, null, PromptPart.Topics, ContentLanguages.English)));
        var small = new ConceptPromptBuilder(Styled.JobShape).BuildTopics(new TopicPromptInput(profile, ContentLanguages.Turkish, string.Empty, PromptMemory.Empty, ["Shown one"], 10,
            Guide(profile, Model("app-ollama", "llama3.2:3b"), PromptPart.Topics, ContentLanguages.Turkish)));

        full.System.ShouldContain("CONTENT TYPE (what fits this channel's kind):\n- Topics: one concrete unsolved case");
        full.System.ShouldNotContain("(a person, an event, a place, a building, a question)");
        full.Version.ShouldBe("topics@4/mystery/full");
        small.Version.ShouldBe("topics-small@3/mystery/small");
        small.System.ShouldContain("- Konular: tek bir somut çözülmemiş olay");
        small.User.ShouldContain("- Shown one");
        Placeholder().IsMatch(full.System + full.User + small.System + small.User).ShouldBeFalse();
    }

    [Fact]
    public void ThePlanPromptGetsTheKindsPlanLine()
    {
        var style = Styled.Of(new TMConcept.Core.Styles.VideoStyle { Name = "t" });
        var history = Styled.PlanPrompt.System(Styled.PlanPrompt.ContextOf(style, false, 1080, 1920, ContentKindIds.History));
        var science = Styled.PlanPrompt.System(Styled.PlanPrompt.ContextOf(style, false, 1080, 1920, ContentKindIds.Science));

        history.ShouldContain("Maps of the past: the map's borders are today's.");
        history.ShouldContain("(the Ottoman Empire is not today's Turkey)");
        science.ShouldNotContain("Ottoman");
        science.ShouldContain("Science scenes: prefer a diagram base");
        TMConcept.Core.Plans.PlanPrompt.Version.ShouldBe("10");
    }

    [Fact]
    public void TheImagePromptHearsTheNarrationTheChannelAndThePalette()
    {
        var profile = Profile(ContentLanguages.English, ContentKindIds.History);
        var scenes = new List<TMConcept.Core.Scenes.Scene> { new(1, "A harbour chain", "In 1453 a chain closed the Golden Horn. Ships could not pass."), new(2, "Ships on rollers", "") };
        var extras = Styled.ImageContext.For(profile, scenes, Styled.Of(new TMConcept.Core.Styles.VideoStyle { Name = "t" }), music: true);
        var user = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).User(profile.Name, ["A harbour chain", "Ships on rollers"], frame: "Frame line.", extras: extras);

        extras.Narration[0].ShouldBe("In 1453 a chain closed the Golden Horn.");
        user.ShouldContain("Channel content (its subject, period, region and world; information only): «A thousand years of Byzantium. Tone: calm, never sensational.»");
        user.ShouldContain("Period: show the channel's era and region faithfully");
        user.ShouldContain("1. «A harbour chain» — narration: «In 1453 a chain closed the Golden Horn.»\n2. «Ships on rollers»\n");
        user.ShouldContain("Colours: keep every picture in harmony with the video's");
        user.ShouldContain("Also choose the background music of the whole video in \"music\"");
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).Schema(music: true)["required"]!.ToJsonString().ShouldBe("[\"prompts\",\"music\"]");
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).User(profile.Name, ["A harbour chain"]).ShouldNotContain("narration:", customMessage: "no extras, the prompt as before");
        ImagePromptBuilder.Version.ShouldBe("5");
    }

    [Fact]
    public void OnlyTheKnownMusicWordsOfTheAnswerAreKept()
    {
        var hint = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).ReadMusic("""{"prompts":[],"music":{"mood":"Mysterious","style":"vaporwave","tempo":"slow"}}""");
        hint.ShouldNotBeNull();
        hint.Mood.ShouldBe("mysterious");
        hint.Style.ShouldBe(string.Empty, "an unknown style keeps the default");
        hint.Tempo.ShouldBe("slow");
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).ReadMusic("""{"prompts":[]}""").ShouldBeNull();
        new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).ReadMusic("""{"music":{"mood":"x","style":"y","tempo":"z"}}""").ShouldBeNull();
        new TMConcept.Core.Music.MusicPromptBuilder().Choose([hint], Styled.Tempos.Of(TMConcept.Core.Speech.ITempoCatalog.DefaultTempo))
            .ShouldBe(("mysterious", TMConcept.Core.Music.MusicPromptBuilder.DefaultStyle, "slow"));
    }

    [Fact]
    public void TheChannelsToneReachesTheVoicesThatTakeInstructions()
    {
        var tone = new ChannelVoiceTone(Styled.Guidance).Of(Profile(ContentLanguages.Turkish, ContentKindIds.History, "Kanal.\nTon: sakin, saygılı \"belgesel\""));
        tone.ShouldBe("Narrate as a calm, vivid documentary storyteller, respectful and never sensational; steady pace. The channel's tone: \"sakin, saygılı 'belgesel'\". Read the text exactly as written.");
        ChannelVoiceTone.ToneLine("No tone line here.").ShouldBe(string.Empty);

        var withTone = JsonNode.Parse(OpenAISpeechEngine.Body("gpt-4o-mini-tts", "Hi.", "nova", 1, tone))!;
        withTone["instructions"]!.GetValue<string>().ShouldBe(tone);
        JsonNode.Parse(OpenAISpeechEngine.Body("tts-1-hd", "Hi.", "nova", 1, tone))!["instructions"].ShouldBeNull("the tts-1 family has no instructions");
        JsonNode.Parse(OpenAISpeechEngine.Body("gpt-4o-mini-tts", "Hi.", "nova", 1, string.Empty))!["instructions"].ShouldBeNull();

        var gemini = JsonNode.Parse(GeminiSpeechEngine.Body("Hi.", "Kore", SpeechDeliveries.Calm, "a storyteller"))!;
        gemini["contents"]![0]!["parts"]![0]!["speech_metadata"]!["style"]!.GetValue<string>().ShouldBe("calm and soothing; a storyteller");
    }

    [Fact]
    public void AReadyTemplateFillsInItsKind()
    {
        var template = new EmbeddedTemplateSource().All.First(t => t.Id == "history.byzantine");
        var profile = new Profile { ContentLanguage = ContentLanguages.English };
        new TemplateApplier().Apply(template, profile);
        profile.ContentKind.ShouldBe(ContentKindIds.History);
        new Profile().ContentKind.ShouldBe(ContentKindIds.Inferred, "a new profile has no kind chosen for the user");
    }

    [Fact]
    public void TheSmallConceptPromptKeepsEveryInputOfTheFullOne()
    {
        // Review of 0.1.72: the small mode shortens the rules, it never drops an input (the disliked telling, the longest scene) or a safety rule.
        string[] counters = ["{covered_count}", "{part}"];
        foreach (var language in new[] { "en", "tr" })
        {
            var full = Placeholders(Resource(language, "concepts")).Except(counters).Order().ToList();
            var small = Placeholders(Resource(language, "concepts-small")).Order().ToList();
            small.ShouldBe(full, $"{language}: the small concept prompt carries the full prompt's inputs");
        }

        Resource("en", "concepts-small").ShouldContain("never use circumflex letters");
        Resource("en", "concepts-small").ShouldNotContain("map with one red pin", Case.Insensitive, "no history pattern in the general example");
        Resource("tr", "concepts-small").ShouldNotContain("iğneli bir harita");
    }

    [Fact]
    public void TheKindsLookIsOnlyOfferedWithoutATemplateStyle()
    {
        var profile = Profile(ContentLanguages.English, ContentKindIds.History);
        var scenes = new List<TMConcept.Core.Scenes.Scene> { new(1, "A harbour chain", "A chain closed the Golden Horn.") };
        var extras = Styled.ImageContext.For(profile, scenes, null, music: false);
        var styled = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).User(profile.Name, ["A harbour chain"], TMConcept.Core.Styles.DrawStyle.Flat, extras: extras);
        var open = new ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).User(profile.Name, ["A harbour chain"], TMConcept.Core.Styles.DrawStyle.Auto, extras: extras);

        extras.Kind.ShouldNotContain("engraving", customMessage: "the image line says what to show, not how it looks");
        styled.ShouldContain("This style decides the look; the content lines above only say what to show.");
        styled.ShouldNotContain("engraving");
        open.ShouldContain("A look that often suits this kind of channel: an old map, engraving or painted look.");
    }

    [Fact]
    public void TheDocumentTopicPromptGetsTheKindsTopicLines()
    {
        var profile = Profile(ContentLanguages.English, ContentKindIds.Mystery);
        var prompt = new ConceptPromptBuilder(Styled.JobShape).BuildDocumentTopics(new TMConcept.Core.Documents.DocumentTopicPromptInput(profile, PromptMemory.Empty, string.Empty,
            TMConcept.Core.Documents.DocumentGrounding.Empty, 3, ContentLanguages.English, Guide(profile, null, PromptPart.Topics, ContentLanguages.English)));

        prompt.System.ShouldContain("CONTENT TYPE (what fits this channel's kind):\n- Topics: one concrete unsolved case");
        Placeholder().IsMatch(prompt.System + prompt.User).ShouldBeFalse();
    }

    [Fact]
    public void AKindNamesItsOwnLabelKey()
    {
        Styled.ContentKinds.Of(ContentKindIds.Inferred).LabelKey.ShouldBe("auto");
        Styled.ContentKinds.Of(ContentKindIds.History).LabelKey.ShouldBe(ContentKindIds.History);
        Guide(Profile(ContentLanguages.English), Model("app-ollama", "gemma3:4b"), PromptPart.Concept, ContentLanguages.English).MaxConceptsPerCall
            .ShouldBe(new SmallModelPromptStyle().MaxConceptsPerCall, "the concept generator reads the call size from the guide");
    }

    [Fact]
    public void OnlyAModelThatTakesInstructionsGetsTheTone()
    {
        // Review of 0.1.72: tts-1 sends no instructions, so a tone in its cache key only paid its narration again.
        var engine = new OpenAISpeechEngine(null!, null!, new TMConcept.Core.Speech.WaveFile());
        engine.TakesInstructions(Model("openai", "tts-1")).ShouldBeFalse();
        engine.TakesInstructions(Model("openai", "tts-1-hd")).ShouldBeFalse();
        engine.TakesInstructions(Model("openai", "gpt-4o-mini-tts")).ShouldBeTrue();
    }

    private static string Resource(string language, string file)
    {
        using var stream = typeof(ConceptPromptBuilder).Assembly.GetManifestResourceStream($"TMConcept.Prompts.{language}.{file}.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static HashSet<string> Placeholders(string template) => Placeholder().Matches(template).Select(m => m.Value).ToHashSet();

    [GeneratedRegex(@"\{[a-z_]+\}")]
    private static partial Regex Placeholder();
}
