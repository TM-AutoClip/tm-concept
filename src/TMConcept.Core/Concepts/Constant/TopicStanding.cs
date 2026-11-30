namespace TMConcept.Core.Concepts;

/// <summary>
/// Where a past concept's topic stands for new suggestions (release 3, the developer's decision 4 of 29 Nov 2026; <see cref="TopicHistory"/>).
/// Not stored: read again from the concepts, videos and votes at every press.
/// </summary>
public enum TopicStanding
{
    /// <summary>Its video was made (or its topic's video, by a sibling concept): never suggested again, not even reworded.</summary>
    Produced = 0,

    /// <summary>
    /// Written as a concept, no video yet (new, approved, queued, or trashed without a reason or for its telling): "yeniden denenebilir", may be
    /// suggested again with a different angle or type; the duplicate check never throws a new concept away for being close to it.
    /// </summary>
    Retryable = 1,

    /// <summary>Trashed for its topic, no video: explicitly disliked, never suggested again and listed apart as a warning.</summary>
    Disliked = 2,
}
