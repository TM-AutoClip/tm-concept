namespace TMConcept.Core.Plans;

/// <summary>
/// Reads, checks and cleans the app drawer's plan answer (0.1.33; a DI service since S6 of the code layout report, B20: the plan rules come
/// from DI, <see cref="IPlanRule"/>). Every finding is in English, for the log and the plan's single repair request.
/// </summary>
public interface IPlanReader
{
    /// <summary>The plan rules, in the order they are applied.</summary>
    IReadOnlyList<IPlanRule> Rules { get; }

    /// <summary>The scenes of an answer in its order (fewer than asked, or none); tolerant of thinking, a code fence and missing fields.</summary>
    IReadOnlyList<PlanItem> Read(string? answer);

    /// <summary>What does not fit <paramref name="count"/> scenes (empty = usable): the scene count, a missing or doubled scene.</summary>
    IReadOnlyList<string> Problems(IReadOnlyList<PlanItem> items, int count);

    /// <summary>
    /// What does not fit the scenes of <paramref name="check"/> (the structure, <see cref="Problems(IReadOnlyList{PlanItem}, int)"/>) and then
    /// what breaks the plan rules (<see cref="Rules"/>, in order); empty = usable as it is. Everything goes into the single repair request.
    /// </summary>
    IReadOnlyList<string> Problems(IReadOnlyList<PlanItem> items, PlanCheck check);

    /// <summary>
    /// Whether the repaired answer is used instead of the first: it may not break the structure more (a lost scene weighs more than any rule),
    /// and with the same structure it may not have more findings.
    /// </summary>
    bool Better(IReadOnlyList<PlanItem> repaired, IReadOnlyList<PlanItem> first, PlanCheck check);

    /// <summary>
    /// The plans in scene order, each cleaned (<paramref name="sentences"/>: the number of narration sentences of every scene;
    /// <paramref name="pictures"/>: whether each scene has a generated image). A scene the answer left out gets its picture, or a title,
    /// without beats. <paramref name="textBottom"/> (0.1.71): the lowest y a box is kept at, the frame's
    /// (<see cref="Frames.SubtitleBand.TextTop"/>: 0.75 tall, 0.7 wide).
    /// </summary>
    IReadOnlyList<PlanItem> Clean(IReadOnlyList<PlanItem> items, IReadOnlyList<int> sentences, IReadOnlyList<bool> pictures,
        double textBottom = PlanLimits.SubtitleTop);
}
