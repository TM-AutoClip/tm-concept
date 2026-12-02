namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptEditResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptEditResult
{
    /// <summary>See <see cref="ConceptEditResult.Concept"/>.</summary>
    ParsedConcept? Concept { get; }

    /// <summary>See <see cref="ConceptEditResult.CostUsd"/>.</summary>
    decimal CostUsd { get; }

    /// <summary>See <see cref="ConceptEditResult.CostExact"/>.</summary>
    bool CostExact { get; }

    /// <summary>See <see cref="ConceptEditResult.ErrorCode"/>.</summary>
    string ErrorCode { get; }

    /// <summary>Whether a rewritten concept came.</summary>
    bool Succeeded { get; }
}
