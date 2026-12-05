using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.ConceptTypes;
using TMConcept.Core.Interest;
using TMConcept.Core.Profiles;

namespace TMConcept.Tests.Core;

/// <summary>
/// Release 3 (report "concept-konu-istem-yatay" §2-§3): the concept types as classes and resource lines, 1-3 concepts per topic, and the
/// weighted interest in the topic and concept prompts.
/// </summary>
public sealed class ConceptTypePromptTests
{
    /// <summary>Every concept type, as DI registers them (in any order: the catalog sorts them).</summary>
    private static readonly ConceptTypeCatalog Types = new(
    [
        new ListConceptType(), new StoryConceptType(), new MysteryConceptType(), new DocumentaryConceptType(), new ComparisonConceptType(),
        new MythFactConceptType(), new WhatIfConceptType(), new DayInLifeConceptType(), new ExplainerConceptType(),
    ]);

    private static readonly ChannelInterest Interest = new(
        [new InterestTheme("sieges", 60, "The last siege of Constantinople"), new InterestTheme("Greek fire", 40, string.Empty)],
        [new InterestTheme("Tax law", 0, string.Empty)],
        [new StyleShare("list", 67), new StyleShare("story", 33)], ["myth-fact"], 30);

    private static Profile Profile(string language) => new()
    {
        Name = "Byzantium",
        ContentLanguage = language,
        Format = VideoFormat.Vertical,
        TargetSeconds = 60,
        ConceptText = "A thousand years of Byzantium.",
    };

    [Fact]
    public void EveryTypeHasItsLineInBothLanguagesAndTheCatalogFindsItsId()
    {
        Types.All.Select(t => t.Id).ShouldBe(["story", "list", "mystery", "documentary", "comparison", "myth-fact", "what-if", "day-in-life", "explainer"]);
        foreach (var type in Types.All)
        {
            type.Prompt("en").Length.ShouldBeGreaterThan(40, type.Id);
            type.Prompt("tr").Length.ShouldBeGreaterThan(40, type.Id);
            type.Prompt("tr").ShouldNotBe(type.Prompt("en"), type.Id + " has its own Turkish line");
            type.Prompt("tr").IndexOfAny(['â', 'î', 'û']).ShouldBe(-1, "no circumflex letters in a Turkish prompt");
        }

        Types.Find(" LIST ").ShouldBeSameAs(Types.All[1]);
        Types.Find("poem").ShouldBeNull();
        Types.Find(ConceptTypeIds.Auto).ShouldBeNull("empty = the model chooses");
        Should.Throw<ArgumentException>(() => new ConceptTypeCatalog([new ListConceptType(), new ListConceptType()]));
    }

    [Fact]
    public void TheTypesStandInTheCachedPartAndTheLikedStyleGoesOnlyWhenTheModelPicks()
    {
        foreach (var (language, catalog, typeLine, liked, less) in new[]
        {
            (ContentLanguages.English, "CONCEPT TYPES (id: how the video is told):\n- story: ", "TYPE (for every concept): list: ",
                "LIKED STYLE (concept types the user liked, with their share): list 67%, story 33%", "LESS LIKED STYLE: myth-fact"),
            (ContentLanguages.Turkish, "KONSEPT TÜRLERİ (kimlik: video nasıl anlatılır):\n- story: ", "TÜR (her konsept için): list: ",
                "BEĞENİLEN ANLATIM (kullanıcının beğendiği konsept türleri, paylarıyla): list 67%, story 33%", "AZ BEĞENİLEN ANLATIM: myth-fact"),
        })
        {
            var code = OutputLanguages.Of(language).PromptLanguage;
            var free = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(Profile(language), PromptMemory.Empty, string.Empty, 3,
                Types: Types.Guide(ConceptTypeIds.Auto, code), Interest: Interest));
            var chosen = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(Profile(language), PromptMemory.Empty, string.Empty, 3,
                Types: Types.Guide("list", code), Interest: Interest));

            free.System.ShouldContain(catalog, Case.Sensitive);
            free.System.ShouldBe(chosen.System, "the chosen type is in the changing part: the cache holds");
            free.User.ShouldContain(liked, Case.Sensitive);
            free.User.ShouldContain(less, Case.Sensitive);
            free.User.ShouldNotContain(typeLine, Case.Sensitive);
            chosen.User.ShouldContain(typeLine, Case.Sensitive);
            chosen.User.ShouldNotContain(liked, Case.Sensitive, "a chosen type makes the liked tellings moot");
            free.User.ShouldContain("\"tur\":\"…\"", Case.Sensitive, "the answer format asks for the type");
        }
    }

    [Fact]
    public void ATopicWithSeveralConceptsStandsOnOneLinePerConceptWithItsPlace()
    {
        var brief = new TopicBrief(["Greek fire", "Basil II"], 3);
        brief.Count.ShouldBe(6);
        brief.Topics(2, 2).ShouldBe(["Greek fire", "Basil II"]);
        brief.Slots(0, 6)!.Select(s => (s.Sibling, s.Last)).ShouldBe([(1, false), (2, false), (3, true), (1, false), (2, false), (3, true)]);
        new TopicBrief(["x"], 9).PerTopic.ShouldBe(ConceptLimits.PerTopicMax);
        Should.Throw<ArgumentOutOfRangeException>(() => new TopicBrief(Enumerable.Range(1, 34).Select(i => "T" + i).ToList(), 3), "102 concepts is over 100");

        foreach (var (language, line) in new[]
        {
            (ContentLanguages.English, "\n2. «Greek fire» (concept 2 of 3 of this topic: a clearly different angle"),
            (ContentLanguages.Turkish, "\n2. «Greek fire» (bu konunun 3 konseptinden 2.: diğer konseptlerinden açıkça farklı bir açı"),
        })
        {
            var prompt = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(Profile(language), PromptMemory.Empty, string.Empty, 6,
                Topics: brief.Topics(0, 6), Slots: brief.Slots(0, 6)));
            prompt.User.ShouldContain(line, Case.Sensitive);
        }

        var single = new ConceptPromptBuilder(Styled.JobShape).Build(new ConceptPromptInput(Profile(ContentLanguages.English), PromptMemory.Empty, string.Empty, 2,
            Topics: ["Greek fire", "Basil II"], Slots: new TopicBrief(["Greek fire", "Basil II"]).Slots(0, 2)));
        single.User.ShouldContain("\n1. «Greek fire»\n2. «Basil II»\n", Case.Sensitive, "one concept per topic: no place note");
    }

    [Fact]
    public void TheTopicPromptCarriesTheInterestWithItsSharesAndTheRetryableTopics()
    {
        var memory = PastMemory.Build(
            [new Concept { Number = 1, Title = "Hagia Sophia", Status = ConceptStatus.Produced }, new Concept { Number = 2, Title = "Greek fire", ConceptType = "list" }],
            [], ContentLanguages.English);
        var english = new ConceptPromptBuilder(Styled.JobShape).BuildTopics(new TopicPromptInput(Profile(ContentLanguages.English), "en", string.Empty, memory, [], 10,
            Interest: Interest));
        var turkish = new ConceptPromptBuilder(Styled.JobShape).BuildTopics(new TopicPromptInput(Profile(ContentLanguages.English), "tr", string.Empty, memory, [], 10,
            Interest: Interest));

        english.User.ShouldContain("CHANNEL INTEREST (about 70% of the topics close to these themes, in proportion to their share; the other 30% new directions inside the scope):"
            + "\n- «sieges» 60% (e.g. «The last siege of Constantinople»)\n- «Greek fire» 40%\n", Case.Sensitive);
        english.User.ShouldContain("LOW INTEREST (scored low; suggest rarely):\n- «Tax law»", Case.Sensitive);
        english.User.ShouldContain("RETRYABLE (written as a concept, no video yet: may come again with a new angle or another type; [type] = how it was tried):\n- Greek fire [list]",
            Case.Sensitive);
        english.System.ShouldContain("never narrow the channel to them", Case.Sensitive, "the interest steers, it never filters");
        turkish.User.ShouldContain("KANALIN İLGİSİ (konuların yaklaşık %70'i", Case.Sensitive);
        turkish.User.ShouldContain("YENİDEN DENENEBİLİRLER (", Case.Sensitive);

        var none = new ConceptPromptBuilder(Styled.JobShape).BuildTopics(new TopicPromptInput(Profile(ContentLanguages.English), "en", string.Empty, PromptMemory.Empty, [], 10,
            Interest: ChannelInterest.Empty));
        none.User.ShouldBe("Suggest 10 topics now.", "no interest yet: every empty line is left out");
    }
}
