using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Tests;

/// <summary>
/// The prompt memory of a test's concepts: the topic history is sorted by the real <see cref="TopicClassifier"/> (as
/// <see cref="ITopicHistorySource"/> does, here without video records or suggestions), then <see cref="PromptMemoryBuilder.Build"/> runs on it.
/// </summary>
internal static class PastMemory
{
    public static PromptMemory Build(IReadOnlyList<Concept> concepts, IReadOnlyList<string> wishes, string contentLanguage, string? channelContent = null,
        IReadOnlyList<VideoRating>? ratings = null) =>
        new PromptMemoryBuilder(new TMConcept.Core.Duplicates.DuplicateCheck()).Build(concepts, wishes, contentLanguage, History(concepts, ratings), channelContent, ratings);

    public static TopicHistory History(IReadOnlyList<Concept> concepts, IReadOnlyList<VideoRating>? ratings = null) =>
        new TopicClassifier().Classify(new TopicPast(concepts, new HashSet<Guid>(), [], ratings ?? [], []));
}
