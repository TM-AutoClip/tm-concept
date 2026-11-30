using Microsoft.Extensions.Time.Testing;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Interest;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Core;

/// <summary>
/// Release 3 (report "concept-konu-istem-yatay" §3, the developer's decisions 1 and 2 of 29 Nov 2026): concept written &lt; video made &lt; 👍,
/// 👎 below zero; the topic themes steer a share of the suggestions, the style (concept type) is summed apart.
/// </summary>
public sealed class InterestProfilerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static readonly OutputLanguage English = OutputLanguages.Of(ContentLanguages.English);

    private static InterestProfiler Profiler(InterestSettings? settings = null) => new(
        [new ConceptWrittenSignal(), new VideoProducedSignal(), new VideoLikedSignal(), new VideoDislikedSignal(), new TopicTrashedSignal(),
            new StyleLikedSignal(), new StyleDislikedSignal(), new TellingTrashedSignal()],
        new Settings(settings ?? new InterestSettings()), new FakeTimeProvider(Now));

    private static InterestItem Written(string title, string type = "") => new() { Title = title, ConceptType = type, WrittenAt = Now };

    private static InterestItem Made(string title, string type = "") => Written(title, type) with { ProducedAt = Now };

    private static InterestItem Liked(string title, string type = "") => Made(title, type) with { Vote = VideoVote.Like, VotedAt = Now };

    private static InterestItem Disliked(string title, string type = "") => Made(title, type) with { Vote = VideoVote.Dislike, VotedAt = Now };

    [Fact]
    public void ALikedVideoOutweighsAMadeOneWhichOutweighsAWrittenConcept()
    {
        var interest = Profiler().Build([Written("Walls of the city"), Made("Ships of the fleet"), Liked("Coins of the empire"), Written("Mosaics today")],
            English, null);

        interest.Themes.Select(t => t.Label).ShouldBe(["Coins of the empire", "Ships of the fleet", "Mosaics today", "Walls of the city"],
            "10 > 4 > 1: written + made + liked, written + made, written (ties: the longer word first)");
        interest.Themes.Select(t => t.Percent).ShouldBe([63, 25, 6, 6]);
        interest.ExplorePercent.ShouldBe(30);
        interest.SteerPercent.ShouldBe(70);
    }

    [Fact]
    public void TitlesThatShareAWordBecomeOneThemeAndTheChannelsOwnWordNamesNone()
    {
        var interest = Profiler().Build(
            [Liked("Byzantine sieges: Constantinople"), Made("Byzantine sieges of Thessaloniki"), Written("Byzantine coins"), Written("Byzantine bread")],
            English, "Byzantine history");

        interest.Themes[0].Label.ShouldBe("sieges");
        interest.Themes[0].Example.ShouldBe("Byzantine sieges: Constantinople", "the strongest title shows what the theme means");
        interest.Themes.ShouldNotContain(t => t.Label == "Byzantine", "the channel's subject is no theme");
    }

    [Fact]
    public void ADislikedVideoOrATopicDislikeEndsBelowZeroAndIsListedApart()
    {
        var interest = Profiler().Build(
            [Liked("Coins"), Made("Ships"), Written("Walls"), Disliked("Plague years"), Written("Tax law") with { Trash = TrashReason.Topic, TrashedAt = Now }],
            English, null);

        interest.Themes.Select(t => t.Label).ShouldNotContain("Plague years");
        interest.LowThemes.Select(t => t.Label).ShouldBe(["Plague years", "Tax law"], ignoreOrder: true);
        interest.LowThemes.ShouldAllBe(t => t.Percent == 0);
    }

    [Fact]
    public void NothingIsSaidBeforeEnoughWentWellAndOldSignalsFade()
    {
        Profiler().Build([Liked("Coins"), Made("Ships")], English, null).Themes.ShouldBeEmpty("two items would only repeat their titles");

        var old = Liked("Coins") with { WrittenAt = Now.AddDays(-360), ProducedAt = Now.AddDays(-360), VotedAt = Now.AddDays(-360) };
        var interest = Profiler().Build([old, Made("Ships"), Written("Walls")], English, null);
        interest.Themes[0].Label.ShouldBe("Ships", "a like of a year ago weighs an eighth (half-life 120 days): 1.25 < 4");
    }

    [Fact]
    public void TheStyleIsSummedPerConceptTypeApartFromTheTopic()
    {
        var interest = Profiler().Build(
            [Liked("Coins", "list"), Liked("Ships", "list"), Liked("Walls", "story"), Disliked("Plague", "myth-fact"), Made("Bread", "what-if"),
                Written("Taxes", "mystery") with { Trash = TrashReason.Telling, TrashedAt = Now }],
            English, null);

        interest.Styles.Select(s => (s.ConceptType, s.Percent)).ShouldBe([("list", 67), ("story", 33)], "only explicit votes speak about the telling");
        interest.LowStyles.ShouldBe(["mystery", "myth-fact"]);
    }

    [Fact]
    public void TheWeightsAndTheExplorationShareComeFromTheOneProvider()
    {
        var interest = Profiler(new InterestSettings { ExplorePercent = 50, VideoLiked = 0 })
            .Build([Liked("Coins"), Made("Ships"), Written("Walls")], English, null);

        interest.ExplorePercent.ShouldBe(50);
        interest.Themes.Select(t => t.Label).ShouldBe(["Coins", "Ships", "Walls"], "without the like weight a liked video counts as a made one");
        interest.Themes.Select(t => t.Percent).ShouldBe([44, 44, 11]);
    }

    [Fact]
    public void AModelsRunOfManyConceptsAndATopicsSiblingsDoNotOutweighWhatTheUserDid()
    {
        // Release 3 review: "written" is the user's pick. A run of 100 concepts shares at most 3 points; the three siblings of a topic share one.
        var run = Guid.NewGuid();
        var many = Enumerable.Range(1, 100).Select(i => Written("Viking raid " + i) with { RunId = run }).ToList();
        var interest = Profiler(new InterestSettings { ThemeShareMinItems = 1_000 })
            .Build([.. many, Liked("Coins of the empire"), Made("Ships of the fleet")], English, null);

        interest.Themes.Select(t => t.Label).Take(2).ShouldBe(["Coins of the empire", "Ships of the fleet"], "10 and 4 before the run's 3");
        interest.Themes.Select(t => t.Percent).ShouldBe([59, 24, 18]);

        var siblings = new[] { "A", "B", "C" }.Select(x => Written("Greek fire " + x) with { Topic = "Greek fire" }).ToList();
        Profiler().Build([.. siblings, Made("Ships of the fleet"), Written("Walls of the city")], English, null)
            .Themes.Select(t => t.Percent).ShouldBe([67, 17, 17], "three concepts of one picked topic are one pick (1), as one written concept");
    }

    private sealed class Settings(InterestSettings current) : IInterestSettingsProvider
    {
        public InterestSettings Current { get; } = current;
    }
}
