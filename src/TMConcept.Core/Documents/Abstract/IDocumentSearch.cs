namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentSearch"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentSearch
{
    /// <summary>See <see cref="DocumentSearch.Query"/>.</summary>
    string Query { get; }

    /// <summary>See <see cref="DocumentSearch.Chunks"/>.</summary>
    IReadOnlyList<DocumentChunk> Chunks { get; }

    /// <summary>See <see cref="DocumentSearch.Vectors"/>.</summary>
    IReadOnlyDictionary<Guid, float[]> Vectors { get; }

    /// <summary>See <see cref="DocumentSearch.QueryVector"/>.</summary>
    float[]? QueryVector { get; }

    /// <summary>See <see cref="DocumentSearch.TokenBudget"/>.</summary>
    int TokenBudget { get; }

    /// <summary>The passages already sent by this run (none = empty).</summary>
    IReadOnlySet<Guid> Used { get; }

    /// <summary>Where the spread starts in each document (0 = at its start; kept within 0–1).</summary>
    double Phase { get; }
}
