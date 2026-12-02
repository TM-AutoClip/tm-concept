namespace TMConcept.Core.Concepts;

/// <summary>What one concept run is asked for (<see cref="ConceptBrief"/>; code layout: the brief is read through this contract).</summary>
public interface IConceptBrief
{
    /// <summary>How many concepts the run writes.</summary>
    int Count { get; }

    /// <summary>The text of the prompt's extra-request line (empty = no line).</summary>
    string ExtraPrompt { get; }

    /// <summary>The topics of the batch of <paramref name="size"/> concepts at <paramref name="offset"/>; null = the prompt has no TOPICS block.</summary>
    IReadOnlyList<string>? Topics(int offset, int size);

    /// <summary>The concepts of the batch at <paramref name="offset"/> with their topic and place; null = the brief has no topic slots.</summary>
    IReadOnlyList<ConceptSlot>? Slots(int offset, int size);

    /// <summary>The concept type chosen for every concept of the run; empty = the model picks.</summary>
    string ConceptType { get; }

    /// <summary>Whether the concepts are grounded in the profile's documents.</summary>
    bool Grounded { get; }
}
