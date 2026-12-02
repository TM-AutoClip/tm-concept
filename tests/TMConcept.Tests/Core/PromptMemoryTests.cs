using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;

namespace TMConcept.Tests.Core;

/// <summary>
/// The profile's past as the prompts send it: capped, condensed, dislikes and wishes apart (10 Nov 2026). Release 3: only what became a video
/// is covered; a concept without a video is retryable and listed apart with its type.
/// </summary>
public sealed class PromptMemoryTests
{
    private static Concept Of(int number, string title, ConceptStatus status = ConceptStatus.New) =>
        new() { Number = number, Title = title, Summary = "s", Status = status };

    [Fact]
    public void AThousandConceptsStayUnderTheCapWithTheNewestFortyListedAndTheRightTotal()
    {
        var concepts = Enumerable.Range(1, 1000).Select(i => (i % 5) switch
        {
            0 => Of(i, $"Nika Riot — Part {i / 5}", ConceptStatus.Produced),
            1 => Of(i, $"The Vikings in Miklagard, saga {i}", ConceptStatus.Produced),
            2 => Of(i, $"Hagia Sophia, year {i}", ConceptStatus.Produced),
            3 => Of(i, $"Walls of Theodosius, gate {i}", ConceptStatus.Produced),
            _ => Of(i, $"Emperor number {i} and his court", ConceptStatus.Produced),
        }).ToList();

        var memory = PastMemory.Build(concepts, [], ContentLanguages.English);

        memory.CoveredCount.ShouldBe(1000);
        memory.Covered!.Length.ShouldBeLessThanOrEqualTo(PromptMemoryLimits.CoveredMaxCharacters + 3);
        var lines = memory.Covered.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBeLessThanOrEqualTo(PromptMemoryLimits.CoveredNewest + PromptMemoryLimits.CoveredThemeLines);
        lines[0].ShouldBe("- Nika Riot — Part 200", "newest first");
        lines.ShouldContain("- Hagia Sophia, year 997", "release 3: every covered concept is a video, no mark needed");
        lines.Take(PromptMemoryLimits.CoveredNewest).Select(l => l[2..])
            .ShouldBe(concepts.OrderByDescending(c => c.Number).Take(PromptMemoryLimits.CoveredNewest).Select(c => c.Title));
        var older = lines.Skip(PromptMemoryLimits.CoveredNewest).ToList();
        older.ShouldContain(l => l.StartsWith("- Nika Riot — Part 1–", StringComparison.Ordinal), "a series is one line");
        older.ShouldContain(l => l.Contains("×", StringComparison.Ordinal) && l.Contains("Vikings", StringComparison.Ordinal), "a theme with its count");
        older.ShouldContain(l => l.StartsWith("- Sophia ×", StringComparison.Ordinal));
        older.Count.ShouldBeLessThanOrEqualTo(PromptMemoryLimits.CoveredThemeLines);
    }

    [Fact]
    public void ThemesCountEveryTitleThatSharesTheWordWhereverItStands()
    {
        var older = new[] { "Vikings at the walls", "How the Vikings traded", "1500 years of Hagia Sophia", "The mosaics of Hagia Sophia", "Greek fire" };

        var lines = new PromptMemoryBuilder(new TMConcept.Core.Duplicates.DuplicateCheck()).Condense(older, OutputLanguages.Of(ContentLanguages.English));

        lines.ShouldContain("Vikings ×2: Vikings at the walls; How the Vikings traded");
        lines.ShouldContain("Sophia ×2: 1500 years of Hagia Sophia; The mosaics of Hagia Sophia");
        lines.ShouldContain("Greek fire", "a single title stays as it is");
    }

    [Fact]
    public void AVeryLongHistoryIsCutFromTheOlderLinesFirst()
    {
        var concepts = Enumerable.Range(1, 3000).Select(i => Of(i, new string((char)('a' + (i % 26)), 85) + i, ConceptStatus.Produced)).ToList();

        var memory = PastMemory.Build(concepts, [], ContentLanguages.English);

        memory.Covered!.Length.ShouldBeLessThanOrEqualTo(PromptMemoryLimits.CoveredMaxCharacters + 3);
        memory.CoveredCount.ShouldBe(3000, "the heading still tells how many there are");
        memory.Covered.ShouldStartWith("\n- " + concepts[^1].Title + "\n", Case.Sensitive, "the newest stay");
    }

    [Fact]
    public void OnlyTheNewestDislikesAndTrimmedWishesGo()
    {
        var at = DateTimeOffset.UtcNow;
        var concepts = Enumerable.Range(1, 15).Select(i => new Concept
        {
            Number = i,
            Title = "Topic " + i,
            Summary = new string('x', 400),
            Status = ConceptStatus.Trashed,
            TrashReason = i % 2 == 0 ? TrashReason.Topic : TrashReason.Telling,
            DecidedAtUtc = at.AddMinutes(i),
        }).ToList();
        var wishes = Enumerable.Range(1, 8).Select(i => "Wish " + i + " " + new string('w', 300)).ToList();

        var memory = PastMemory.Build(concepts, wishes, ContentLanguages.English);

        memory.DislikedTopics!.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(7);
        memory.DislikedTelling!.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(8);
        memory.DislikedTelling.ShouldStartWith("\n- Topic 15: ");
        memory.DislikedTelling.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .ShouldAllBe(l => l.Length <= 2 + ConceptLimits.TitleMax + 2 + PromptMemoryLimits.DislikeSummaryMax);
        var sent = memory.Wishes!.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        sent.Length.ShouldBe(8);
        sent[0].ShouldStartWith("- «Wish 1 ");
        sent.ShouldAllBe(l => l.Length <= PromptMemoryLimits.WishMax + 4);
        memory.CoveredCount.ShouldBe(0, "release 3: none of them became a video");
        memory.Retryable.ShouldBeNull("the telling dislikes are retryable but listed in their own block, the topic dislikes are disliked");

        var many = Enumerable.Range(1, 30).Select(i => new Concept { Number = i, Title = "T" + i, Status = ConceptStatus.Trashed, TrashReason = TrashReason.Topic,
            DecidedAtUtc = at.AddMinutes(i) }).ToList();
        var capped = PastMemory.Build(many, [], ContentLanguages.English);
        capped.DislikedTopics!.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(PromptMemoryLimits.DislikesEach + PromptMemoryLimits.DislikedOlderLines,
            "the newest one per line, the older ones condensed into a few more lines (not dropped)");
        capped.DislikedTopics.ShouldStartWith("\n- T30\n");
        capped.DislikedTopics.ShouldContain("\n- T20", Case.Sensitive, "the newest of the older dislikes still steers the model");
        capped.CoveredCount.ShouldBe(0, "a topic dislike without a video is disliked, never covered (the topic memory still blocks it)");
    }

    [Fact]
    public void LongTitlesLeaveRoomForTheCondensedOlderHistory()
    {
        string[] themes = ["Vikings", "Hagia Sophia", "Theodosian walls", "Greek fire", "Nika riot", "Iconoclasm"];
        var concepts = Enumerable.Range(1, 1000)
            .Select(i => Of(i, (themes[i % themes.Length] + $" and the long untold story number {i} of the city by the sea ").PadRight(80, 'x')[..80],
                ConceptStatus.Produced))
            .ToList();

        var memory = PastMemory.Build(concepts, [], ContentLanguages.English);

        memory.Covered!.Length.ShouldBeLessThanOrEqualTo(PromptMemoryLimits.CoveredMaxCharacters + 3);
        memory.CoveredCount.ShouldBe(1000);
        var lines = memory.Covered.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines[0].ShouldContain(concepts[^1].Title, Case.Sensitive, "the newest stays first");
        var themed = lines.Where(l => l.Contains('×', StringComparison.Ordinal)).ToList();
        themed.Count.ShouldBeGreaterThanOrEqualTo(4, "80-character titles must not push every condensed line out");
        themed.ShouldContain(l => l.Contains("Vikings", StringComparison.Ordinal));
        themed.ShouldContain(l => l.Contains("Iconoclasm", StringComparison.Ordinal));
    }

    [Fact]
    public void TheChannelsOwnSubjectNamesNoThemeSoTheLinesNameItsSubThemes()
    {
        string[] subjects = ["Mohács", "Çaldıran", "Kanuni", "Lale Devri", "Yeniçeri", "Tersane"];
        var older = Enumerable.Range(1, 60).Select(i => $"Osmanlı ve {subjects[i % subjects.Length]}: olay {i}").ToList();

        foreach (var content in new[] { "Osmanlı tarihi", null })
        {
            var lines = new PromptMemoryBuilder(new TMConcept.Core.Duplicates.DuplicateCheck()).Condense(older, OutputLanguages.Of(ContentLanguages.Turkish), content);

            lines.ShouldNotContain(l => l.StartsWith("Osmanlı ×", StringComparison.Ordinal), content ?? "a word most titles share");
            lines.ShouldContain(l => l.StartsWith("Mohács ×10", StringComparison.Ordinal), content ?? "a word most titles share");
            lines.ShouldContain(l => l.StartsWith("Yeniçeri ×10", StringComparison.Ordinal), content ?? "a word most titles share");
        }
    }

    [Fact]
    public void ATellingDislikeSendsItsOpeningSentenceNotItsTopic()
    {
        var disliked = new Concept
        {
            Number = 1,
            Title = "The Nika riot",
            Summary = "The riot of 532. What the viewer learns.",
            Content = "[on screen: map of the Hippodrome]\n[pause 1 s] Here are ten dates you must know. First, 532.\n[on screen: crowd]\nMore.",
            Status = ConceptStatus.Trashed,
            TrashReason = TrashReason.Telling,
        };

        var memory = PastMemory.Build([disliked], [], ContentLanguages.English);

        memory.DislikedTelling.ShouldBe("\n- The Nika riot: Here are ten dates you must know.");
    }

    [Fact]
    public void AConceptWithoutAVideoIsRetryableWithItsTypeAndAVideoIsCovered()
    {
        Concept[] concepts =
        [
            Of(1, "Hagia Sophia", ConceptStatus.Produced),
            new() { Number = 2, Title = "Greek fire", Status = ConceptStatus.Approved, ConceptType = "list" },
            Of(3, "Basil II"),
            new() { Number = 4, Title = "The Nika riot", Status = ConceptStatus.Trashed, TrashReason = TrashReason.None },
            new() { Number = 5, Title = "Iconoclasm", Status = ConceptStatus.Trashed, TrashReason = TrashReason.Topic },
        ];

        var memory = PastMemory.Build(concepts, [], ContentLanguages.English);

        memory.Covered.ShouldBe("\n- Hagia Sophia");
        memory.CoveredCount.ShouldBe(1);
        memory.Retryable.ShouldBe("\n- The Nika riot\n- Basil II\n- Greek fire [list]", "newest first, with the type it was tried as; trashed without a reason may come back");
        memory.DislikedTopics.ShouldBe("\n- Iconoclasm", "an explicit dislike stays apart");
    }

    [Fact]
    public void AnEmptyProfileHasNoPast()
    {
        PastMemory.Build([], [], ContentLanguages.Turkish).ShouldBe(PromptMemory.Empty);
    }
}
