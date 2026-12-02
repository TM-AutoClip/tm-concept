namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchAlternate"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchAlternate
{
    /// <summary>See <see cref="ResearchAlternate.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="ResearchAlternate.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="ResearchAlternate.Url"/>.</summary>
    string Url { get; }
}
