namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchHit"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchHit
{
    /// <summary>See <see cref="ResearchHit.BackendId"/>.</summary>
    string BackendId { get; }

    /// <summary>See <see cref="ResearchHit.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="ResearchHit.Url"/>.</summary>
    string Url { get; }

    /// <summary>See <see cref="ResearchHit.Language"/>.</summary>
    string Language { get; }

    /// <summary>A short description (shown, never sent to the model).</summary>
    string Snippet { get; }

    /// <summary>The key one thing's versions share (empty = the address).</summary>
    string EntityKey { get; }

    /// <summary>The same article in other languages.</summary>
    IReadOnlyList<ResearchAlternate> Alternates { get; }

    /// <summary>The text itself, when the backend gave it (empty = fetch <see cref="Url"/>).</summary>
    string InlineText { get; }

    /// <summary>Place in its backend's answer.</summary>
    int Rank { get; }
}
