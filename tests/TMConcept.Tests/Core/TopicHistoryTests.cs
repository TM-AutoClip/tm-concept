using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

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
}
