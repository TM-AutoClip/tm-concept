using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Interest;

/// <summary>The read side of <see cref="InterestItem"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IInterestItem
{
    /// <summary>Title (the concept's, or the rating's copy).</summary>
    string Title { get; }

    /// <summary>The suggested topic it was written for (empty when unknown).</summary>
    string Topic { get; }

    /// <summary>The concept type it was told as (empty when unknown).</summary>
    string ConceptType { get; }

    /// <summary>When the concept was written (for a rated video whose concept is gone: when it was rated, so it still counts written + made + vote).</summary>
    DateTimeOffset? WrittenAt { get; }

    /// <summary>The run that wrote the concept (null for a hand-written concept or a rated video whose concept is gone).</summary>
    Guid? RunId { get; }

    /// <summary>
    /// The part of one "concept written" this item counts (1 = a whole one). Set by <see cref="IInterestProfiler"/> from
    /// <see cref="InterestSettings"/>: the concepts of one topic share one, the topicless concepts of one run share at most
    /// <see cref="InterestSettings.RunWrittenMax"/>.
    /// </summary>
    double WrittenShare { get; }

    /// <summary>When its video was made (null = none).</summary>
    DateTimeOffset? ProducedAt { get; }

    /// <summary>The vote on its video (null = none).</summary>
    VideoVote? Vote { get; }

    /// <summary>When it was voted.</summary>
    DateTimeOffset? VotedAt { get; }

    /// <summary>Why it is in the trash (<see cref="TrashReason.None"/> = not trashed or no reason).</summary>
    TrashReason Trash { get; }

    /// <summary>When it was trashed.</summary>
    DateTimeOffset? TrashedAt { get; }
}
