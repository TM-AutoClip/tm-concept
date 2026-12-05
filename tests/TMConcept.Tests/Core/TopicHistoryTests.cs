using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Storage.Stores;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Core;

/// <summary>
/// Release 3 (report "concept-konu-istem-yatay" §1, the developer's decision 4 of 29 Nov 2026): only a topic made into a video never comes
/// again; a concept without a video is retryable; a topic trashed for its topic stays disliked.
/// </summary>
public sealed class TopicHistoryTests
{
    private static Concept Of(int number, string title, ConceptStatus status = ConceptStatus.New, TrashReason reason = TrashReason.None, string topic = "") =>
        new() { Number = number, Title = title, Status = status, TrashReason = reason, Topic = topic };

    [Fact]
    public void OnlyAVideoBlocksATopicAndEveryConceptWithoutOneMayComeBack()
    {
        var byStatus = Of(1, "Hagia Sophia", ConceptStatus.Produced);
        var byRecord = Of(2, "Greek fire", ConceptStatus.Trashed);
        var byVote = Of(3, "Basil II", ConceptStatus.Approved);
        var approved = Of(4, "The Nika riot", ConceptStatus.Approved);
        var queued = Of(5, "Theodora", ConceptStatus.Queued);
        var telling = Of(6, "The Varangian Guard", ConceptStatus.Trashed, TrashReason.Telling);
        var none = Of(7, "Mosaics", ConceptStatus.Trashed);
        var disliked = Of(8, "Iconoclasm", ConceptStatus.Trashed, TrashReason.Topic);

        var history = new TopicClassifier().Classify(new TopicPast([byStatus, byRecord, byVote, approved, queued, telling, none, disliked],
            new HashSet<Guid> { byRecord.Id }, ["The last siege"], [new VideoRating { ConceptId = byVote.Id, Title = "Basil II", Vote = VideoVote.Like }], []));

        history.Produced.Select(c => c.Title).ShouldBe(["Basil II", "Greek fire", "Hagia Sophia"], "newest first; a status, a video record or a vote is a video");
        history.Retryable.Select(c => c.Title).ShouldBe(["Mosaics", "The Varangian Guard", "Theodora", "The Nika riot"]);
        history.Disliked.Select(c => c.Title).ShouldBe(["Iconoclasm"]);
        history.Blocked.ShouldBe(["hagia sophia", "greek fire", "basil ii", "iconoclasm", "the last siege"], ignoreOrder: true);
        history.Soft(approved.Id).ShouldBeTrue("a duplicate of a concept without a video is only similar");
        history.Soft(byStatus.Id).ShouldBeFalse();
        history.Soft(disliked.Id).ShouldBeFalse();
        history.Of(telling.Id).ShouldBe(TopicStanding.Retryable);
        history.Of(Guid.NewGuid()).ShouldBe(TopicStanding.Retryable, "a new concept blocks nothing");
    }

    [Fact]
    public void ATopicIsDoneOnceOneOfItsConceptsBecameAVideo()
    {
        var made = Of(1, "Greek fire: the secret weapon", ConceptStatus.Produced, topic: "Greek fire");
        var sibling = Of(2, "How Greek fire was made", topic: "greek FIRE");
        var other = Of(3, "Basil II", topic: "Basil II");

        var history = new TopicClassifier().Classify(TopicPast.Of([made, sibling, other]));

        history.Produced.ShouldContain(sibling, "its topic got a video through its sibling");
        history.Retryable.ShouldBe([other]);
        history.Blocked.ShouldContain("greek fire", "the topic itself (the model renamed the concept)");
        history.Blocked.ShouldContain("how greek fire was made");
    }

    [Fact]
    public void APickedSuggestionWithoutItsConceptsTopicStaysBlockedWhileAnOldMadeConceptHasNoTopic()
    {
        // Before release 3 a concept did not keep its topic and the model renamed it: the old picked suggestion may be one of the made videos.
        var oldMade = Of(1, "Trebizond: the last Byzantine city", ConceptStatus.Produced);
        var retried = Of(2, "Greek fire, told as a list", topic: "Greek fire");

        var history = new TopicClassifier().Classify(new TopicPast([oldMade, retried], new HashSet<Guid>(), [], [], ["The fall of Trebizond", "Greek fire"]));

        history.Blocked.ShouldContain("the fall of trebizond", "an old picked suggestion no concept carries as its topic keeps its text blocked");
        history.Blocked.ShouldNotContain("greek fire", "a picked suggestion with its concept follows that concept: no video yet, retryable");

        var fresh = new TopicClassifier().Classify(new TopicPast([retried, Of(3, "Basil II", ConceptStatus.Produced, topic: "Basil II")], new HashSet<Guid>(), [], [],
            ["The fall of Trebizond"]));
        fresh.Blocked.ShouldNotContain("the fall of trebizond", "with every made concept carrying its topic a picked suggestion blocks nothing by itself");
    }

    [Fact]
    public async Task ATopicMadeIntoAVerticalVideoIsClosedOnlyForVerticalVideos()
    {
        // Plan 0.1.92: the topic memory is kept per direction; the interest weights stay shared.
        var none = CancellationToken.None;
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Kanal", Format = VideoFormat.Vertical };
        await new ProfileStore(h.Database).SaveAsync(profile, none);
        var tall = new Concept { ProfileId = profile.Id, Title = "Greek fire", Topic = "Greek fire", Format = VideoFormat.Vertical, Summary = "s", Content = "c", Language = "en" };
        var wide = new Concept { ProfileId = profile.Id, Title = "Basil II", Topic = "Basil II", Format = VideoFormat.Horizontal, Summary = "s", Content = "c", Language = "en" };
        var rated = new Concept { ProfileId = profile.Id, Title = "Theodora", Topic = "Theodora", Format = VideoFormat.Vertical, Summary = "s", Content = "c", Language = "en" };
        await new ConceptStore(h.Database).AddAsync([tall, wide, rated], none);
        var videos = new VideoStore(h.Database);
        await videos.AddAsync(new VideoRecord { ProfileId = profile.Id, ConceptId = tall.Id, Title = "Greek fire", Width = 1080, Height = 1920 }, [], none);
        await videos.AddAsync(new VideoRecord { ProfileId = profile.Id, ConceptId = wide.Id, Title = "Basil II", Width = 1920, Height = 1080 }, [], none);
        await videos.AddAsync(new VideoRecord { ProfileId = profile.Id, Title = "Old siege", Folder = "old" }, [], none);
        await new VideoRatingStore(h.Database).SaveAsync(new VideoRating { ProfileId = profile.Id, ConceptId = rated.Id, Title = "Theodora" }, none);
        await new VideoRatingStore(h.Database).SaveAsync(new VideoRating { ProfileId = profile.Id, Title = "Lost one", VideoGroup = "lost" }, none);
        var source = new TopicHistorySource(new ConceptStore(h.Database), videos, new VideoRatingStore(h.Database), new TopicSuggestionStore(h.Database),
            new TopicClassifier(), Styled.JobShape, Styled.Members);

        var vertical = await source.ReadAsync(new JobShapeSource(profile, null), none);
        profile.Format = VideoFormat.Horizontal;
        var horizontal = await source.ReadAsync(new JobShapeSource(profile, null), none);

        vertical.Blocked.ShouldContain("greek fire");
        vertical.Blocked.ShouldContain("theodora", "a vote counts in its concept's direction");
        vertical.Blocked.ShouldNotContain("basil ii", "a horizontal video closes its topic only for horizontal videos");
        vertical.Produced.Select(c => c.Title).ShouldBe(["Theodora", "Greek fire"]);
        horizontal.Blocked.ShouldContain("basil ii");
        horizontal.Blocked.ShouldNotContain("greek fire", "a topic with a vertical video may be suggested again for a horizontal one");
        horizontal.Blocked.ShouldNotContain("theodora");
        horizontal.Produced.Select(c => c.Title).ShouldBe(["Basil II"]);
        horizontal.Retryable.ShouldBeEmpty("the vertical concepts are not in the horizontal memory at all");
        foreach (var history in new[] { vertical, horizontal })
        {
            history.Blocked.ShouldContain("old siege", "a video without a picture size cannot be placed: it counts in every direction");
            history.Blocked.ShouldContain("lost one", "a vote whose concept is gone counts in every direction");
        }
    }

    [Fact]
    public async Task TheDuplicateHistoryHoldsTheConceptsOfOneDirection()
    {
        // Plan 0.1.92: a new concept is compared (word by word and by its vector) only with the concepts of its own direction.
        var none = CancellationToken.None;
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Kanal" };
        await new ProfileStore(h.Database).SaveAsync(profile, none);
        var store = new ConceptStore(h.Database);
        await store.AddAsync([
            new Concept { ProfileId = profile.Id, Title = "Greek fire", Format = VideoFormat.Vertical, Summary = "s", Content = "c", Language = "en" },
            new Concept { ProfileId = profile.Id, Title = "Basil II", Format = VideoFormat.Horizontal, Summary = "s", Content = "c", Language = "en" },
        ], none);

        (await store.HistoryAsync(profile.Id, VideoFormat.Vertical, none)).Select(s => s.Title).ShouldBe(["Greek fire"]);
        (await store.HistoryAsync(profile.Id, VideoFormat.Horizontal, none)).Select(s => s.Title).ShouldBe(["Basil II"]);
    }

    [Fact]
    public async Task APickedTopicBoundInOneDirectionIsNotBlockedInTheOtherAndARunKeepsItsDirection()
    {
        // Plan 0.1.92 review: a picked suggestion a horizontal concept carries follows that concept; an old made vertical concept without a
        // topic (before release 3) keeps only the suggestions no concept carries blocked. The fixed-direction read ignores the profile's
        // current choice (a concept run keeps the direction it writes in).
        var none = CancellationToken.None;
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Kanal", Format = VideoFormat.Horizontal };
        await new ProfileStore(h.Database).SaveAsync(profile, none);
        await new ConceptStore(h.Database).AddAsync([
            new Concept { ProfileId = profile.Id, Title = "The old fall", Status = ConceptStatus.Produced, Format = VideoFormat.Vertical, Summary = "s", Content = "c", Language = "en" },
            new Concept { ProfileId = profile.Id, Title = "Basil the Bulgar-slayer", Topic = "Basil II", Format = VideoFormat.Horizontal, Summary = "s", Content = "c", Language = "en" },
        ], none);
        var store = new TopicSuggestionStore(h.Database);
        var bound = new TopicSuggestion { ProfileId = profile.Id, Text = "Basil II" };
        var unbound = new TopicSuggestion { ProfileId = profile.Id, Text = "Greek fire" };
        await store.AddAsync([bound, unbound], none);
        await store.MarkPickedAsync([bound.Id, unbound.Id], none);
        var source = new TopicHistorySource(new ConceptStore(h.Database), new VideoStore(h.Database), new VideoRatingStore(h.Database), store,
            new TopicClassifier(), Styled.JobShape, Styled.Members);

        var vertical = await source.ReadAsync(profile, VideoFormat.Vertical, none);

        vertical.Blocked.ShouldContain("the old fall");
        vertical.Blocked.ShouldNotContain("basil ii", "a topic picked for a horizontal concept is not closed for vertical videos");
        vertical.Blocked.ShouldContain("greek fire", "a picked suggestion no concept carries may be one of the old made videos");
        vertical.Retryable.ShouldBeEmpty("the horizontal concept is not in the vertical memory even though the profile chose horizontal");
    }
}
