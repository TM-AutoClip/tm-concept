namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptBatch"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptBatch
{
    /// <summary>See <see cref="ConceptBatch.Index"/>.</summary>
    int Index { get; }

    /// <summary>See <see cref="ConceptBatch.Batches"/>.</summary>
    int Batches { get; }

    /// <summary>See <see cref="ConceptBatch.Accepted"/>.</summary>
    IReadOnlyList<Concept> Accepted { get; }

    /// <summary>See <see cref="ConceptBatch.RejectedDuplicates"/>.</summary>
    int RejectedDuplicates { get; }

    /// <summary>See <see cref="ConceptBatch.CostUsd"/>.</summary>
    decimal CostUsd { get; }

    /// <summary>See <see cref="ConceptBatch.TopicsMade"/>.</summary>
    IReadOnlyList<string>? TopicsMade { get; }

    /// <summary>The topic slots of a <see cref="TopicBrief"/> batch that got a concept (empty for any other run).</summary>
    IReadOnlyList<ConceptSlot> SlotsMade { get; }
}
