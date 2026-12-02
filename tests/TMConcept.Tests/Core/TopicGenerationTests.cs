using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;
using TMConcept.Tests.Desktop;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Core;

/// <summary>A <see cref="TopicBrief"/>: one concept per ticked topic, in order, each batch with its own slice, no extra request (fake model only).</summary>
public sealed class TopicGenerationTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static IReadOnlyList<string> Topics(int count) => Enumerable.Range(1, count).Select(i => "Topic " + i).ToList();

    private static async Task<(Profile Profile, ResolvedModel Model)> PrepareAsync(DesktopHarness h)
    {
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "Byzantine history." };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "anthropic", Label = "mine", Secret = "fake-test-key-0123456789abcdef" }, None);

        // An earlier run that measured short concepts, so a batch of 20 fits its max_tokens.
        await h.Get<IRunStore>().AddAsync(new Run
        {
            ProfileId = profile.Id,
            Kind = RunKind.Concepts,
            Status = RunStatus.Succeeded,
            Accepted = 20,
            OutputTokens = 20 * 1_000,
            StartedAtUtc = DateTimeOffset.UtcNow.AddDays(-2),
            FinishedAtUtc = DateTimeOffset.UtcNow.AddDays(-2),
        }, None);
        var sonnet = h.Get<IModelCatalog>().Find("anthropic", "claude-sonnet-5-5")!;
        var key = (await h.Get<IApiKeyStore>().ListAsync("anthropic", None)).First();
        return (profile, new ResolvedModel(sonnet, key, string.Empty));
    }

    private static string Block(int from, int to) =>
        "TOPICS (one concept each, in order):" + string.Concat(Enumerable.Range(from, to - from + 1).Select(i => $"\n{i - from + 1}. «Topic {i}»"));

    [AvaloniaFact]
    public async Task FortyFiveTopicsRunAsTwentyTwentyFiveAndEveryBatchCarriesItsSliceAndNoExtraRequest()
    {
        var fake = new FakeChat().Concepts(FakeChat.Distinct(20)).Concepts(FakeChat.Distinct(20)).Concepts(FakeChat.Distinct(5));
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        var (profile, model) = await PrepareAsync(h);

        var result = await h.Get<IConceptGenerator>().GenerateAsync(new ConceptRequest(profile, new TopicBrief(Topics(45)), model), null, null, None);

        result.Run.Requested.ShouldBe(45, "the count is the number of topics");
        result.Run.ExtraPrompt.ShouldBeEmpty();
        result.Accepted.Count.ShouldBe(45);
        fake.Requests.Count.ShouldBe(3);
        fake.Requests[0].User.ShouldContain(Block(1, 20) + "\nREQUESTED: 20 new concepts.");
        fake.Requests[1].User.ShouldContain(Block(21, 40) + "\nREQUESTED: 20 new concepts.");
        fake.Requests[2].User.ShouldContain(Block(41, 45) + "\nREQUESTED: 5 new concepts.");
        fake.Requests[1].User.ShouldNotContain("«Topic 20»");
        fake.Requests.ShouldAllBe(r => !r.User.Contains("EXTRA REQUEST"), "a topic run sends no extra request (0.1.12 leaked it)");
    }

    [AvaloniaFact]
    public async Task AnIdeaRunSendsItsIdeaAndCountAndNeverTopics()
    {
        var fake = new FakeChat().Concepts(FakeChat.Distinct(3));
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        var (profile, model) = await PrepareAsync(h);

        var result = await h.Get<IConceptGenerator>().GenerateAsync(new ConceptRequest(profile, new IdeaBrief("  a calm tone ", 3), model), null, null, None);

        result.Run.Requested.ShouldBe(3);
        result.Run.ExtraPrompt.ShouldBe("a calm tone");
        var user = fake.Requests.Single().User;
        user.ShouldContain("EXTRA REQUEST: «a calm tone»");
        user.ShouldContain("REQUESTED: 3 new concepts.");
        user.ShouldNotContain("TOPICS (one concept each");
    }

    [AvaloniaFact]
    public async Task ACutSecondBatchReportsOnlyTheTopicsOfItsCompleteConcepts()
    {
        var full = FakeChat.Json(FakeChat.Distinct(8));
        var starts = new List<int>();
        for (var at = full.IndexOf("{\"baslik\"", StringComparison.Ordinal); at >= 0; at = full.IndexOf("{\"baslik\"", at + 1, StringComparison.Ordinal))
        {
            starts.Add(at);
        }

        var fake = new FakeChat()
            .Concepts(FakeChat.Distinct(20))
            .Answer(_ => throw new ProviderException("cut")
            {
                Code = "truncated",
                ChargedUsage = new ChatUsage(1000, 0, 0, 30_000),
                PartialText = full[..(starts[7] + 12)],
            });
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        var (profile, model) = await PrepareAsync(h);
        var batches = new List<ConceptBatch>();

        var result = await h.Get<IConceptGenerator>().GenerateAsync(new ConceptRequest(profile, new TopicBrief(Topics(45)), model),
            new ForwardProgress<ConceptBatch>(batches.Add), null, None);

        result.ErrorCode.ShouldBe("truncated");
        result.Accepted.Count.ShouldBe(27);
        batches.SelectMany(b => b.TopicsMade).ShouldBe(Enumerable.Range(1, 27).Select(i => "Topic " + i).ToList(),
            "7 of the second batch came back; the page keeps topics 28-45 ticked");
        fake.Requests.Count.ShouldBe(2);
    }

    [AvaloniaFact]
    public async Task EverySavedBatchReportsTheTopicsItMadeAndAFailedBatchNone()
    {
        var fake = new FakeChat()
            .Concepts(FakeChat.Distinct(20))
            .Answer(_ => throw new ProviderException("overloaded") { Code = "http", ChargedUsage = new ChatUsage(0, 0, 0, 0) });
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        var (profile, model) = await PrepareAsync(h);
        var batches = new List<ConceptBatch>();

        var result = await h.Get<IConceptGenerator>().GenerateAsync(new ConceptRequest(profile, new TopicBrief(Topics(45)), model),
            new ForwardProgress<ConceptBatch>(batches.Add), null, None);

        result.ErrorCode.ShouldBe("http");
        batches.Single().TopicsMade.ShouldBe(Enumerable.Range(1, 20).Select(i => "Topic " + i).ToList(),
            "the page takes these off its list even when a later batch fails");
    }

    [Fact]
    public void TopicBriefRefusesMoreThan100AndNone()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new TopicBrief(Topics(101)), "never cut silently");
        Should.Throw<ArgumentOutOfRangeException>(() => new TopicBrief([]));
        new TopicBrief(Topics(100)).Count.ShouldBe(100);
    }

    [AvaloniaFact]
    public async Task EstimateOfATopicBriefCountsTheTopics()
    {
        using var h = new DesktopHarness();
        var (profile, model) = await PrepareAsync(h);
        var generator = h.Get<IConceptGenerator>();

        var idea = await generator.EstimateAsync(profile, new IdeaBrief(string.Empty, 45), string.Empty, model.Model, string.Empty, None);
        var topics = await generator.EstimateAsync(profile, new TopicBrief(Topics(45)), string.Empty, model.Model, string.Empty, None);
        var fewer = await generator.EstimateAsync(profile, new TopicBrief(Topics(3)), string.Empty, model.Model, string.Empty, None);

        topics.MaxUsd.ShouldBeGreaterThan(idea.MaxUsd, "45 concepts either way, and every batch's prompt also carries its topics");
        topics.MinUsd.ShouldBeGreaterThan(idea.MinUsd);
        fewer.MaxUsd.ShouldBeLessThan(topics.MaxUsd, "3 ticked topics are 3 concepts");
    }

    [AvaloniaFact]
    public async Task ATopicWithTwoConceptsKeepsItsTopicAndTypesAndOnlyAVideoMakesARepeatADuplicate()
    {
        // Release 3: two concepts per topic, the model picks the types; a sibling or an earlier concept without a video is only "similar",
        // an earlier concept made into a video still makes a repeat a duplicate; an unknown type is kept as none.
        static string Item(string title, string type) => "{\"baslik\":\"" + title + "\",\"ozet\":\"" + Guid.NewGuid().ToString("N") + "\","
            + FakeChat.SceneList("The story of " + title) + ",\"tur\":\"" + type + "\"}";
        var answer = "{\"konseptler\":[" + string.Join(",", Item("Greek fire weapon", "story"), Item("Greek fire weapon", "LIST"),
            Item("Basil the emperor", "mystery"), Item("Hagia Sophia dome", "poem")) + "]}";
        var fake = new FakeChat().Answer(_ => new ChatResponse(answer, new ChatUsage(1000, 0, 0, 2000), null, "end_turn", "req-1"));
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        var (profile, model) = await PrepareAsync(h);
        var store = h.Get<IConceptStore>();
        Concept retry = new() { ProfileId = profile.Id, Title = "Basil the emperor", Summary = "s", Content = "c", Language = "en" };
        Concept made = new() { ProfileId = profile.Id, Title = "Hagia Sophia dome", Summary = "s", Content = "c", Language = "en" };
        await store.AddAsync([retry, made], None);
        await store.SetStatusAsync([made.Id], ConceptStatus.Produced, None);
        var batches = new List<ConceptBatch>();

        var result = await h.Get<IConceptGenerator>().GenerateAsync(new ConceptRequest(profile, new TopicBrief(["Greek fire", "Basil II"], 2), model),
            new ForwardProgress<ConceptBatch>(batches.Add), null, None);

        var user = fake.Requests.Single().User;
        user.ShouldContain("1. «Greek fire» (concept 1 of 2 of this topic: a clearly different angle", Case.Sensitive);
        user.ShouldContain("4. «Basil II» (concept 2 of 2 of this topic:", Case.Sensitive);
        user.ShouldNotContain("TYPE (for every concept)", Case.Sensitive, "the model picks the types");
        fake.Requests[0].System.ShouldContain("CONCEPT TYPES (id: how the video is told):\n- story: ", Case.Sensitive);
        result.Run.Requested.ShouldBe(4, "two topics × two concepts");
        result.RejectedDuplicates.ShouldBe(1, "a repeat of a video is still a duplicate");
        result.Accepted.Select(c => (c.Topic, c.ConceptType)).ShouldBe([("Greek fire", "story"), ("Greek fire", "list"), ("Basil II", "mystery")]);
        result.Accepted[1].DuplicateNote.ShouldStartWith("similar:", Case.Sensitive, "a sibling is never thrown away");
        result.Accepted[2].DuplicateNote.ShouldStartWith("similar:", Case.Sensitive, "an earlier concept without a video is retryable");
        batches.SelectMany(b => b.TopicsMade).ShouldBe(["Greek fire", "Basil II"], "a topic is done once its last concept is written");
        var saved = await store.ListAsync(profile.Id, [ConceptStatus.New], false, None);
        saved.Where(c => c.RunId == result.Run.Id).Select(c => c.ConceptType).ShouldBe(["mystery", "list", "story"], ignoreOrder: true);
    }

    [AvaloniaFact]
    public async Task AChosenTypeGoesToEveryConceptAndAnUnknownAnswerKeepsNone()
    {
        static string Item(string title, string type) => "{\"baslik\":\"" + title + "\",\"ozet\":\"" + Guid.NewGuid().ToString("N") + "\","
            + FakeChat.SceneList("The story of " + title) + ",\"tur\":\"" + type + "\"}";
        var titles = FakeChat.Distinct(2);
        var fake = new FakeChat()
            .Answer(_ => new ChatResponse("{\"konseptler\":[" + Item(titles[0], "story") + "]}", new ChatUsage(1000, 0, 0, 2000), null, "end_turn", "r"))
            .Answer(_ => new ChatResponse("{\"konseptler\":[" + Item(titles[1], "poem") + "]}", new ChatUsage(1000, 0, 0, 2000), null, "end_turn", "r"));
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        var (profile, model) = await PrepareAsync(h);
        var generator = h.Get<IConceptGenerator>();

        var chosen = await generator.GenerateAsync(new ConceptRequest(profile, new IdeaBrief(string.Empty, 1) { ConceptType = "list" }, model), null, null, None);
        var free = await generator.GenerateAsync(new ConceptRequest(profile, new IdeaBrief(string.Empty, 1), model), null, null, None);

        fake.Requests[0].User.ShouldContain("TYPE (for every concept): list: a ranked countdown", Case.Sensitive);
        fake.Requests[1].User.ShouldNotContain("TYPE (for every concept)", Case.Sensitive);
        fake.Requests[1].System.ShouldBe(fake.Requests[0].System, "the chosen type is in the changing part: the cache holds");
        chosen.Accepted.Single().ConceptType.ShouldBe("list", "the user's choice wins over the model's answer");
        free.Accepted.Single().ConceptType.ShouldBeEmpty("an unknown type is kept as none");
    }
}
