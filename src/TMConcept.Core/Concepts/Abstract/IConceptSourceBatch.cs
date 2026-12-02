using TMConcept.Core.Documents;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptSourceBatch"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptSourceBatch
{
    /// <summary>See <see cref="ConceptSourceBatch.ExtraPrompt"/>.</summary>
    string ExtraPrompt { get; }

    /// <summary>See <see cref="ConceptSourceBatch.Topics"/>.</summary>
    IReadOnlyList<string>? Topics { get; }

    /// <summary>See <see cref="ConceptSourceBatch.Grounding"/>.</summary>
    DocumentGrounding? Grounding { get; }

    /// <summary>See <see cref="ConceptSourceBatch.MaxOutputTokens"/>.</summary>
    int? MaxOutputTokens { get; }

    /// <summary>See <see cref="ConceptSourceBatch.Size"/>.</summary>
    int? Size { get; }

    /// <summary>See <see cref="ConceptSourceBatch.EstimatedTokens"/>.</summary>
    long EstimatedTokens { get; }

    /// <summary>The batch's concepts with their topic and place among that topic's concepts (release 3; null = the topics are numbered as they are).</summary>
    IReadOnlyList<ConceptSlot>? Slots { get; }
}
