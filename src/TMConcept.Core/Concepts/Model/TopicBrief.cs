namespace TMConcept.Core.Concepts;

/// <summary>
/// "Generate selected" on the concept page: <see cref="PerTopic"/> concepts (1-3, release 3; 1 until then) per ticked topic, in the list's
/// order, the concepts of one topic next to each other. No extra request goes with it and the count is topics × per topic. None or more
/// than <see cref="ConceptLimits.CountMax"/> concepts is refused here rather than cut silently; the page turns its button off with the
/// reason before that. A second press after a cut run passes the siblings each topic already got (<c>written</c>), so a half-done topic of
/// three gets only its missing concepts, numbered on from where it stopped.
/// </summary>
public sealed record TopicBrief : ConceptBrief, ITopicBrief
{
    private readonly IReadOnlyList<ConceptSlot> _slots;

    /// <summary>
    /// Creates the brief of <paramref name="list"/> with <paramref name="perTopic"/> concepts each (kept within 1-<see cref="ConceptLimits.PerTopicMax"/>);
    /// <paramref name="written"/>: how many concepts a topic already got in an earlier, cut run (its slots go on from the next sibling; a topic
    /// with all of them written is left out).
    /// </summary>
    public TopicBrief(IReadOnlyList<string> list, int perTopic = 1, IReadOnlyDictionary<string, int>? written = null)
    {
        ArgumentNullException.ThrowIfNull(list);
        PerTopic = Math.Clamp(perTopic, 1, ConceptLimits.PerTopicMax);
        var each = PerTopic;
        int Done(string topic) => Math.Clamp(written?.GetValueOrDefault(topic) ?? 0, 0, each);
        List = list.Where(t => Done(t) < each).ToList();
        _slots = List.SelectMany(t => Enumerable.Range(Done(t) + 1, each - Done(t)).Select(i => new ConceptSlot(t, i, each))).ToList();
        ArgumentOutOfRangeException.ThrowIfLessThan(_slots.Count, ConceptLimits.CountMin, nameof(list));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(_slots.Count, ConceptLimits.CountMax, nameof(list));
    }

    /// <summary>The ticked topics still to write, in order.</summary>
    public IReadOnlyList<string> List { get; }

    /// <summary>Concepts per topic (1-<see cref="ConceptLimits.PerTopicMax"/>).</summary>
    public int PerTopic { get; }

    /// <inheritdoc />
    public override int Count => _slots.Count;

    /// <inheritdoc />
    public override string ExtraPrompt => string.Empty;

    /// <inheritdoc />
    public override IReadOnlyList<string> Topics(int offset, int size) => _slots.Skip(offset).Take(size).Select(s => s.Topic).ToList();

    /// <inheritdoc />
    public override IReadOnlyList<ConceptSlot> Slots(int offset, int size) => _slots.Skip(offset).Take(size).ToList();
}
