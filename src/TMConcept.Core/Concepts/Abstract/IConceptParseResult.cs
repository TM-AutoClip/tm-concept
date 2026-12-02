namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptParseResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptParseResult
{
    /// <summary>See <see cref="ConceptParseResult.Concepts"/>.</summary>
    IReadOnlyList<ParsedConcept> Concepts { get; }

    /// <summary>See <see cref="ConceptParseResult.Problems"/>.</summary>
    IReadOnlyList<string> Problems { get; }

    /// <summary>See <see cref="ConceptParseResult.Truncated"/>.</summary>
    bool Truncated { get; }
}
