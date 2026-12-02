namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchRequest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchRequest
{
    /// <summary>See <see cref="ResearchRequest.Subject"/>.</summary>
    string Subject { get; }

    /// <summary>See <see cref="ResearchRequest.Language"/>.</summary>
    string Language { get; }

    /// <summary>Languages the user added.</summary>
    IReadOnlyList<string> ExtraLanguages { get; }

    /// <summary>Addresses the user gave (fetched as they are, no search).</summary>
    IReadOnlyList<string> Urls { get; }

    /// <summary>Pages fetched at most (1–<see cref="ResearchLimits.PagesMax"/>).</summary>
    int MaxPages { get; }

    /// <summary>Bytes all fetched pages may hold together.</summary>
    long MaxBytes { get; }

    /// <summary>Longest the search, and again the fetching, may take.</summary>
    TimeSpan TimeLimit { get; }
}
