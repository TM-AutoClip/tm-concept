namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QueueItem"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQueueItem
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Profile.</summary>
    Guid ProfileId { get; }

    /// <summary>Concept.</summary>
    Guid ConceptId { get; }

    /// <summary>Order (0 = first).</summary>
    int Position { get; }

    /// <summary>Added (UTC).</summary>
    DateTimeOffset AddedAtUtc { get; }

    /// <summary>Failure code of the last try (<see cref="VideoException.Code"/>; empty = it has not failed).</summary>
    string LastErrorCode { get; }

    /// <summary>Detail of the last failure (the pipeline's English message; the interface shows its own text for the code).</summary>
    string LastErrorDetail { get; }

    /// <summary>What the failed tries of this item paid together (USD): money lost because of the failures.</summary>
    decimal FailedUsd { get; }
}
