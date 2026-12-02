using TMConcept.Core.Documents;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ResearchBrief"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IResearchBrief
{
    /// <summary>The subject the research was about.</summary>
    string Subject { get; }

    /// <summary>How many concepts.</summary>
    int Requested { get; }

    /// <summary>The documents the research saved (empty = not fetched yet; such a brief can only be priced).</summary>
    IReadOnlyList<Guid> DocumentIds { get; }

    /// <summary>Where the passages start in each page (0–1).</summary>
    double Phase { get; }

    /// <summary>See <see cref="ResearchBrief.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="ResearchBrief.ExtraPrompt"/>.</summary>
    string ExtraPrompt { get; }

    /// <summary>See <see cref="ResearchBrief.Grounded"/>.</summary>
    bool Grounded { get; }
}
