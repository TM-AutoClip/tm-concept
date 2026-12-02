namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptSlot"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptSlot
{
    /// <summary>See <see cref="ConceptSlot.Topic"/>.</summary>
    string Topic { get; }

    /// <summary>See <see cref="ConceptSlot.Sibling"/>.</summary>
    int Sibling { get; }

    /// <summary>See <see cref="ConceptSlot.Siblings"/>.</summary>
    int Siblings { get; }

    /// <summary>Whether it is the last concept of its topic (the topic is done once this one is written).</summary>
    bool Last { get; }
}
