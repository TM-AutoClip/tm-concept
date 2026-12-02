namespace TMConcept.Core.Concepts;

/// <summary>
/// What one concept run is asked for. The two ways of the concept page are separate types (0.1.13), so a run cannot mix them: a
/// <see cref="TopicBrief"/> is the ticked topics (exactly one concept each, no extra request, no count of its own) and an
/// <see cref="IdeaBrief"/> is a free idea with a count (never any topics). 0.1.12 had one request with a count, an extra request and a topic
/// list together: the extra request leaked into topic runs and the count was ignored once topics were there.
/// </summary>
public abstract record ConceptBrief : IConceptBrief
{
    /// <summary>How many concepts the run writes (always within <see cref="ConceptLimits.CountMin"/>–<see cref="ConceptLimits.CountMax"/>).</summary>
    public abstract int Count { get; }

    /// <summary>The text of the prompt's extra-request line and of <see cref="Runs.Run.ExtraPrompt"/> (empty = no line).</summary>
    public abstract string ExtraPrompt { get; }

    /// <summary>The topics of the batch of <paramref name="size"/> concepts at <paramref name="offset"/>; null = the prompt has no TOPICS block.</summary>
    public abstract IReadOnlyList<string>? Topics(int offset, int size);

    /// <summary>
    /// The concepts of the batch at <paramref name="offset"/> with their topic and place among that topic's concepts (release 3); null = the
    /// brief has no topic slots (the prompt's TOPICS block then numbers <see cref="Topics"/> as they are).
    /// </summary>
    public virtual IReadOnlyList<ConceptSlot>? Slots(int offset, int size) => null;

    /// <summary>
    /// The concept type chosen for every concept of the run (release 3, <see cref="ConceptTypes.ConceptTypeIds"/>); empty = the model picks
    /// the type of each concept. The concept page sets it from its bar, the same for every source.
    /// </summary>
    public string ConceptType { get; init; } = string.Empty;

    /// <summary>
    /// Whether the concepts are grounded in the profile's documents (0.1.21, "Belgelerden"): the prompt then holds the passages its source
    /// picks and the rules to use only their facts and to name the documents.
    /// </summary>
    public virtual bool Grounded => false;
}
