namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchQuery"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchQuery
{
    /// <summary>See <see cref="ResearchQuery.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="ResearchQuery.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="ResearchQuery.MaxHits"/>.</summary>
    int MaxHits { get; }

    /// <summary>The addresses the user gave (only the addresses backend reads them).</summary>
    IReadOnlyList<string> Urls { get; }

    /// <summary>The read languages a found article's other versions are wanted in (more preferred ones and the ones not searched directly).</summary>
    IReadOnlyList<string> LinkLanguages { get; }
}
