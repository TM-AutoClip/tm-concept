namespace TMConcept.Core.Concepts;

/// <summary>
/// One concept a <see cref="TopicBrief"/> asks for (release 3, the developer's decision 5 of 29 Nov 2026: a topic gives 1-3 concepts): its
/// topic and its place among the concepts of that topic (<see cref="Sibling"/> of <see cref="Siblings"/>, from 1). The prompt asks the
/// concepts of one topic for clearly different angles (and different types when the model chooses them); the duplicate check never throws
/// one away for being close to its sibling.
/// </summary>
public sealed record ConceptSlot(string Topic, int Sibling, int Siblings) : IConceptSlot
{
    /// <summary>Whether it is the last concept of its topic (the topic is done once this one is written).</summary>
    public bool Last => Sibling >= Siblings;
}
