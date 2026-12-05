using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.ContentKinds;
using TMConcept.Core.Costs;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Plans;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Videos;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Core;

/// <summary>
/// Release 4 (report "concept-konu-istem-yatay" §5.2 B, the developer's decision 8 of 29 Nov 2026): long horizontal videos of 8-15 minutes.
/// The limit follows the frame, the scene target the length (a short video keeps its numbers), the concept and topic prompts get the chapter
/// line only for a long video, and the scene plan of a long video is written in parts with one shared system text. Fake model only.
/// </summary>
public sealed partial class LongVideoTests
{
    private static Profile Profile(int seconds, VideoFormat format = VideoFormat.Horizontal, string language = ContentLanguages.English)
    {
        var profile = new Profile
        {
            Name = "Byzantium",
            ContentLanguage = language,
            Format = format,
            ConceptText = "A thousand years of Byzantium.",
            ContentKind = ContentKindIds.History,
        };

        // Plan 0.1.90: the length goes to the field of the profile's direction (through its shape, as the app writes it).
        Styled.Frames.Of(format).WriteSeconds(profile, seconds);
        return profile;
    }

    [Fact]
    public void ATallVideoStaysAShortAndAWideOneMayRunFifteenMinutes()
    {
        Styled.Frames.Of(VideoFormat.Vertical).SecondsMax.ShouldBe(180);
        Styled.Frames.Of(VideoFormat.Horizontal).SecondsMax.ShouldBe(900);
        ProfileLimits.SecondsMax.ShouldBe(900);

        Styled.Lengths.Of(15).Key.ShouldBe("short");
        Styled.Lengths.Of(180).Key.ShouldBe("short");
        Styled.Lengths.Of(181).Key.ShouldBe("long");
        Styled.Lengths.Of(900).Key.ShouldBe("long");
    }

    [Theory]
    [InlineData(480, 27, 21)]
    [InlineData(600, 33, 26)]
    [InlineData(900, 50, 40)]
    public void ALongVideoAimsAtLongerScenes(int seconds, int target, int minimum)
    {
        var length = Styled.Lengths.Of(seconds);

        ConceptSceneCheck.Target(seconds, length).ShouldBe(target, "about one scene every 18 s: 15 minutes are 50 pictures, not 67");
        ConceptSceneCheck.Minimum(seconds, length).ShouldBe(minimum);
        ConceptSceneCheck.MaxSceneWords(ContentLanguages.English, length).ShouldBe(83, "32 s at 2.6 words a second");
        SceneLimitsHoldTheScenes(target);
    }

    [Fact]
    public void ALongNarrationIsJudgedByTheLongLimit()
    {
        var talk = string.Join(" ", Enumerable.Repeat("word", 75));
        var content = string.Join("\n", Enumerable.Range(1, 30).Select(n => $"[on screen: map {n}]\n{talk}"));

        Styled.SceneFormat.Check(content, ContentLanguages.English, 600).ShouldBeEmpty("75 words are about 29 s, inside a long video's 32 s");
        Styled.SceneFormat.Check(content, ContentLanguages.English, 180).ShouldContain(p => p.Kind == SceneProblemKind.LongNarration, "a short video allows 25 s");
    }

    [Fact]
    public void OnlyALongVideosConceptPromptTellsTheChapters()
    {
        var wide = Profile(600);
        var prompt = new ConceptPromptBuilder().Build(new ConceptPromptInput(wide, PromptMemory.Empty, string.Empty, 2,
            Guide: Styled.Guidance.For(wide, null, null, PromptPart.Concept, ContentLanguages.English)));

        prompt.System.ShouldContain("LENGTH: a long-form YouTube video, not a short: tell it in 4–7 chapters");
        prompt.System.ShouldContain("write about 33 scenes (about one scene every 18 s; at least 26)");
        prompt.System.ShouldContain("never more than 83 words or 32 s");
        Placeholder().IsMatch(prompt.System + prompt.User).ShouldBeFalse();

        var shortWide = Profile(150);
        var plain = new ConceptPromptBuilder().Build(new ConceptPromptInput(shortWide, PromptMemory.Empty, string.Empty, 2,
            Guide: Styled.Guidance.For(shortWide, null, null, PromptPart.Concept, ContentLanguages.English)));
        plain.System.ShouldNotContain("LENGTH:");
        plain.System.ShouldContain("about one scene every 13.5 s");

        var turkish = Profile(900, language: ContentLanguages.Turkish);
        var small = new ConceptPromptBuilder().Build(new ConceptPromptInput(turkish, PromptMemory.Empty, string.Empty, 1,
            Guide: Styled.Guidance.For(turkish, null, Model("app-ollama", "gemma3:4b"), PromptPart.Concept, ContentLanguages.Turkish)));
        small.System.ShouldContain("UZUNLUK: uzun YouTube videosu: 4–7 bölüm");
        Placeholder().IsMatch(small.System + small.User).ShouldBeFalse();
    }

    [Fact]
    public void ALongVideosTopicsAreDeepEnoughForChapters()
    {
        var wide = Profile(720);
        var topics = new ConceptPromptBuilder().BuildTopics(new TopicPromptInput(wide, ContentLanguages.English, string.Empty, PromptMemory.Empty, [], 10,
            Styled.Guidance.For(wide, null, null, PromptPart.Topics, ContentLanguages.English)));

        topics.System.ShouldContain("LENGTH: a long video told in chapters: suggest topics deep enough for 4–7 chapters");
        new ConceptPromptBuilder().BuildTopics(new TopicPromptInput(Profile(60, VideoFormat.Vertical), ContentLanguages.English, string.Empty, PromptMemory.Empty,
            [], 10, Styled.Guidance.For(Profile(60, VideoFormat.Vertical), null, null, PromptPart.Topics, ContentLanguages.English))).System.ShouldNotContain("LENGTH:");
    }

    [Fact]
    public void APlanIsSplitIntoEvenPartsOfAShortVideosSize()
    {
        PlanParts.Of(13, 14).ShouldHaveSingleItem().Count.ShouldBe(13);
        PlanParts.Of(50, 14).Select(p => p.Count).ShouldBe([13, 13, 12, 12]);
        PlanParts.Of(50, 14).Select(p => p.First).ShouldBe([1, 14, 27, 39]);
        PlanParts.Of(0, 14).ShouldBeEmpty();

        PlanParts.Answers("a" + PlanParts.Separator + "b", 2).ShouldBe(["a", "b"]);
        PlanParts.Answers("a", 2).ShouldBeEmpty("another part count: every part is planned again");
        PlanParts.Answers("whole", 1).ShouldBe(["whole"], "a short video's kept plan is its one answer");
    }

    [Fact]
    public async Task ALongVideoIsPlannedInPartsWithOneSystemTextAndNotesCallOnlyTheirPart()
    {
        var chat = new FakeChat();
        for (var i = 0; i < 12; i++)
        {
            chat.Answer(r => Answer(Plans(Count(r.User))));
        }

        var input = Input(30, 400);
        var (missing, answer) = await Planner(chat).DraftAsync(Request(input, 400), Steps(), CancellationToken.None);

        missing.ShouldBe(0);
        input.Scenes.ShouldAllBe(s => s.Plan != null);
        chat.Requests.Select(r => r.System).Distinct().ShouldHaveSingleItem("every part reads the same cached system text")
            .ShouldContain("Length: a long video of about 7 minutes, told in chapters and planned in parts");
        foreach (var part in new[] { "Part 1 of 3: these are scenes 1-10", "Part 2 of 3: these are scenes 11-20", "Part 3 of 3: these are scenes 21-30" })
        {
            chat.Requests.ShouldContain(r => r.User.Contains(part, StringComparison.Ordinal));
        }

        chat.Requests.ShouldAllBe(r => r.MaxOutputTokens == PlanLimits.OutputTokens);
        PlanParts.Answers(answer, 3).Count.ShouldBe(3);

        // F10: a note on scene 15 plans only the second part again (its scene 5); the other parts keep their plans without a call.
        var again = new FakeChat();
        for (var i = 0; i < 4; i++)
        {
            again.Answer(r => Answer(Plans(Count(r.User))));
        }

        var revised = Input(30, 400);
        var (left, _) = await Planner(again).DraftAsync(Request(revised, 400) with { Notes = [new SceneNote(15, "show the walls")], Previous = answer }, Steps(),
            CancellationToken.None);
        left.ShouldBe(0);
        again.Requests.ShouldNotBeEmpty();
        again.Requests.ShouldAllBe(r => r.User.Contains("Part 2 of 3", StringComparison.Ordinal));
        again.Requests[0].User.ShouldContain("Scene 5: «show the walls»");
        revised.Scenes.ShouldAllBe(s => s.Plan != null);
    }

    [Fact]
    public async Task AShortsTargetIsPlannedAsAShortWhenItsNarrationRunsLong()
    {
        // Review of release 4: the plan's length is the profile's target, as the concept's; 190 s of narration of a 180 s vertical Short
        // is one call without the chapter line.
        var chat = new FakeChat();
        for (var i = 0; i < 4; i++)
        {
            chat.Answer(r => Answer(Plans(Count(r.User))));
        }

        var input = Input(20, 190, 1080, 1920);
        var (missing, answer) = await Planner(chat).DraftAsync(Request(input, 180), Steps(), CancellationToken.None);

        missing.ShouldBe(0);
        chat.Requests.ShouldNotBeEmpty();
        chat.Requests.ShouldAllBe(r => !r.System.Contains("Length:", StringComparison.Ordinal));
        chat.Requests.ShouldAllBe(r => !r.User.Contains("Part 1 of", StringComparison.Ordinal));
        chat.Requests[0].User.ShouldContain("20 scenes");
        answer.ShouldNotContain(PlanParts.Separator);
    }

    [Fact]
    public void AShortVideoIsOnePlanCallWithoutALengthLine()
    {
        var context = Styled.PlanPrompt.ContextOf(null, false, 1920, 1080, string.Empty, 150);
        Styled.PlanPrompt.System(context).ShouldNotContain("Length:");
        context.Length.ShouldNotBeNull().PlanScenesPerCall.ShouldBeGreaterThanOrEqualTo(TMConcept.Core.Scenes.SceneLimits.MaxScenes);
        Styled.PlanPrompt.System(Styled.PlanPrompt.ContextOf(null, false, 1920, 1080)).ShouldBe(Styled.PlanPrompt.System(context),
            "an unknown length writes the short video's system text");
    }

    [Fact]
    public void TheImagePromptCallGrowsWithTheScenes()
    {
        ImagePromptBuilderTokens(13).ShouldBe(4000, "a short video keeps its 4 000 tokens");
        ImagePromptBuilderTokens(50).ShouldBe(12500);
    }

    [Fact]
    public void TheEstimateCountsALongDrawnVideosPlanOncePartByPart()
    {
        // Review of release 4: the parts line counts every part (with its repair) and the code line nothing, so no part is counted twice;
        // the notes line counts every part again at the plan budget. A short video stays one code call.
        var code = new TMConcept.Providers.Catalog.EmbeddedModelCatalog().Find("anthropic", "claude-sonnet-5-5").ShouldNotBeNull();
        var costs = new CostCalculator();
        var codeCost = new VideoCodeCost(costs, Styled.CodePrompt);
        var plans = new PlanPartsCost(costs, Styled.PlanPrompt, Styled.Lengths, new TMConcept.Core.Plans.PlanDrawer(), Styled.JobShape);
        var engine = new TMConcept.Tests.Desktop.VideoPageTests.FakeEngine();
        var drawn = Styled.Of(new TMConcept.Core.Styles.VideoStyle { Production = { Drawer = TMConcept.Core.Styles.SceneDrawer.App, PlanReview = true } });
        var wide = Profile(480);
        CostEstimate Price(IVideoCostLine line, int scenes) => Only(line).Estimate([Concept(scenes, wide)], wide, engine, code, null, null, true, drawn);

        Price(new CodeCallCostLine(codeCost, plans), 30).ShouldBe(CostEstimate.Zero, "30 scenes are three plan parts: the parts line counts them");
        var parts = Price(new PlanPartsCostLine(plans), 30);
        parts.OutputTokensMax.ShouldBe(3L * PlanLimits.OutputTokens, "three parts at the plan budget, not a 64 000-token code call on top");
        var notes = Price(new PlanNotesCostLine(codeCost, plans, new TMConcept.Core.Plans.PlanDrawer()), 30);
        notes.MinUsd.ShouldBe(0m);
        notes.MaxUsd.ShouldBeGreaterThan(0m);
        notes.MaxUsd.ShouldBeLessThan(parts.MaxUsd, "every part again without the repairs");

        Price(new PlanPartsCostLine(plans), 8).ShouldBe(CostEstimate.Zero, "eight scenes are one plan call");
        Price(new CodeCallCostLine(codeCost, plans), 8).MaxUsd.ShouldBeGreaterThan(0m, "a short drawn video keeps its code line");
    }

    [Fact]
    public void TheImagePromptEstimateReachesTheCallsBudget()
    {
        // Review of release 4: the call asks for 250 tokens a scene (12 500 at 50 scenes); the estimate's high end is that budget.
        var code = new TMConcept.Providers.Catalog.EmbeddedModelCatalog().Find("anthropic", "claude-sonnet-5-5").ShouldNotBeNull();
        var image = new CatalogModel { Provider = "fal", Id = "test-image", Name = "test-image", ImageUsd = 0.01m };
        var wide = Profile(900);
        var line = new ImagePromptsCostLine(new CostCalculator(), Styled.Frames, Styled.ImageContext, new TMConcept.Core.Images.ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces), new TMConcept.Core.Videos.QualityRules(), Styled.JobShape);

        var estimate = Only(line).Estimate([Concept(50, wide)], wide, null, code, image, null, true);
        estimate.OutputTokensMax.ShouldBe(new TMConcept.Core.Images.ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).OutputTokens(50));
        estimate.OutputTokensMax.ShouldBe(12500);
        estimate.OutputTokensMin.ShouldBe(VideoCostEstimator.PromptTokensPerScene * 50 / 2);
    }

    private static VideoCostEstimator Only(IVideoCostLine line) =>
        new(new CostCalculator(), Styled.Resolver, new VideoCodeCost(new CostCalculator(), Styled.CodePrompt), [line], Styled.SceneFormat, Styled.PlanPrompt,
            Styled.Tempos, Styled.Motions, Styled.Frames, new TMConcept.Core.Plans.PlanDrawer(), new TMConcept.Core.Videos.QualityRules(), Styled.JobShape);

    /// <summary>
    /// A concept of <paramref name="profile"/> written in its direction with its length (plan 0.1.90: a job's direction and length are the
    /// concept's, as the concept generator writes them).
    /// </summary>
    private static Concept Concept(int scenes, Profile profile)
    {
        var talk = string.Join(" ", Enumerable.Repeat("word", 40));
        var written = new JobShapeSource(profile, null);
        return new Concept
        {
            ProfileId = profile.Id, Title = "The long siege", Summary = "s", Language = "en",
            Format = Styled.JobShape.FormatOf(written), TargetSeconds = Styled.JobShape.SecondsOf(written),
            Content = string.Join("\n", Enumerable.Range(1, scenes).Select(n => $"[on screen: the walls {n}]\n{talk}")),
        };
    }

    private static int ImagePromptBuilderTokens(int scenes) => new TMConcept.Core.Images.ImagePromptBuilder(Styled.DrawStyleCatalog, Styled.MusicPieces).OutputTokens(scenes);

    private static void SceneLimitsHoldTheScenes(int target)
    {
        TMConcept.Core.Scenes.SceneLimits.MaxScenes.ShouldBeGreaterThan(target);
        var words = new ConceptPromptBuilder().Words(ContentLanguages.English, ProfileLimits.SecondsMax);
        ((int)(words * NarrationRate.EnglishCharactersPerWord * (1 + NarrationRate.SceneLineShare))).ShouldBeLessThan(ConceptLimits.ContentMax,
            "a 15-minute English script with its scene lines fits a concept");
    }

    private static int Count(string user) => int.Parse(PartCount().Match(user).Groups["n"].Value, System.Globalization.CultureInfo.InvariantCulture);

    private static string Plans(int count) =>
        "{\"scenes\":[" + string.Join(",", Enumerable.Range(1, count).Select(n =>
            $$"""{"scene":{{n}},"base":"title","title":"Part {{n}}","region":[],"nodes":[],"links":[],"anchors":[],"beats":[]}""")) + "]}";

    private static ChatResponse Answer(string text) => new(text, new ChatUsage(100, 0, 0, 100), null, "end_turn", "r");

    private static ScenePlanner Planner(FakeChat chat) =>
        new(chat, new CostCalculator(), Styled.PlanPrompt, Styled.PlanReader, Styled.Transitions, Styled.JsonRetry,
            NullLogger<ScenePlanner>.Instance);

    private static VideoStepProgress Steps() => new([(VideoStepKind.Code, 1)], null);

    private static RenderInput Input(int scenes, double seconds, int width = 1920, int height = 1080)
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
        new ResolvedModel(new CatalogModel { Provider = "anthropic", Id = "test-model" }, new ApiKey { Secret = "fake-test-key-long-0123" }, string.Empty),
        null, input, null, [], [], Path.GetTempPath(), Guid.NewGuid(), MusicGuide: null, TargetSeconds: target);

    private static CatalogModel Model(string provider, string id) => new() { Provider = provider, Id = id, Name = id };

    [GeneratedRegex(@"\{[a-z_]+\}", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"(?<n>\d+) scenes, language", RegexOptions.CultureInvariant)]
    private static partial Regex PartCount();
}
