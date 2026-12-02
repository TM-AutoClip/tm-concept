using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Interest;

/// <summary>
/// The facts of one past concept (or of a rated video whose concept is gone) the signals read (release 3): its title and topic (the theme
/// words), its concept type and when each thing happened to it (null = it did not).
/// </summary>
public sealed record InterestItem : IInterestItem
{
    /// <summary>Title (the concept's, or the rating's copy).</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The suggested topic it was written for (empty when unknown).</summary>
    public string Topic { get; init; } = string.Empty;

    /// <summary>The concept type it was told as (empty when unknown).</summary>
    public string ConceptType { get; init; } = string.Empty;

    /// <summary>When the concept was written (for a rated video whose concept is gone: when it was rated, so it still counts written + made + vote).</summary>
    public DateTimeOffset? WrittenAt { get; init; }

    /// <summary>The run that wrote the concept (null for a hand-written concept or a rated video whose concept is gone).</summary>
    public Guid? RunId { get; init; }

    /// <summary>
    /// The part of one "concept written" this item counts (1 = a whole one). Set by <see cref="IInterestProfiler"/> from
    /// <see cref="InterestSettings"/>: the concepts of one topic share one, the topicless concepts of one run share at most
    /// <see cref="InterestSettings.RunWrittenMax"/>.
    /// </summary>
    public double WrittenShare { get; init; } = 1;

    /// <summary>When its video was made (null = none).</summary>
    public DateTimeOffset? ProducedAt { get; init; }

    /// <summary>The vote on its video (null = none).</summary>
    public VideoVote? Vote { get; init; }

    /// <summary>When it was voted.</summary>
    public DateTimeOffset? VotedAt { get; init; }

    /// <summary>Why it is in the trash (<see cref="TrashReason.None"/> = not trashed or no reason).</summary>
    public TrashReason Trash { get; init; }

    /// <summary>When it was trashed.</summary>
    public DateTimeOffset? TrashedAt { get; init; }
}
