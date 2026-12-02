namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptRepairItem"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptRepairItem
{
    /// <summary>See <see cref="ConceptRepairItem.Concept"/>.</summary>
    ParsedConcept Concept { get; }

    /// <summary>See <see cref="ConceptRepairItem.Problems"/>.</summary>
    IReadOnlyList<SceneProblem> Problems { get; }
}
