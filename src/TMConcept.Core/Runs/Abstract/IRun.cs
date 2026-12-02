namespace TMConcept.Core.Runs;

/// <summary>The read side of <see cref="Run"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IRun
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Profile (may be empty for a connection test).</summary>
    Guid? ProfileId { get; }

    /// <summary>
    /// The concept an AI edit worked on (<see cref="RunKind.ConceptEdit"/>, 0.1.25), so the video made from it shows what its edits cost;
    /// empty for every other run and for the edits of older versions (never guessed). Not a foreign key: the run outlives its concept.
    /// </summary>
    Guid? ConceptId { get; }

    /// <summary>Kind.</summary>
    RunKind Kind { get; }

    /// <summary>Provider code.</summary>
    string Provider { get; }

    /// <summary>Model id.</summary>
    string Model { get; }

    /// <summary>Label of the API key used (never the key).</summary>
    string KeyLabel { get; }

    /// <summary>Requested items (concepts).</summary>
    int Requested { get; }

    /// <summary>Accepted items.</summary>
    int Accepted { get; }

    /// <summary>Items dropped as duplicates.</summary>
    int RejectedDuplicates { get; }

    /// <summary>Extra prompt of the user.</summary>
    string ExtraPrompt { get; }

    /// <summary>Lower end of the estimate (USD).</summary>
    decimal EstimateMinUsd { get; }

    /// <summary>Upper end of the estimate (USD).</summary>
    decimal EstimateMaxUsd { get; }

    /// <summary>Actual cost (USD).</summary>
    decimal ActualUsd { get; }

    /// <summary>Whether the actual cost is exact (from reported usage) or computed from unit prices.</summary>
    bool CostExact { get; }

    /// <summary>Input tokens (cache reads not included).</summary>
    long InputTokens { get; }

    /// <summary>Input tokens read from the prompt cache.</summary>
    long CachedTokens { get; }

    /// <summary>Input tokens written to the prompt cache.</summary>
    long CacheWriteTokens { get; }

    /// <summary>Output tokens (thinking included).</summary>
    long OutputTokens { get; }

    /// <summary>Started (UTC).</summary>
    DateTimeOffset StartedAtUtc { get; }

    /// <summary>Finished (UTC).</summary>
    DateTimeOffset? FinishedAtUtc { get; }

    /// <summary>State.</summary>
    RunStatus Status { get; }

    /// <summary>Error text (redacted).</summary>
    string Error { get; }
}
