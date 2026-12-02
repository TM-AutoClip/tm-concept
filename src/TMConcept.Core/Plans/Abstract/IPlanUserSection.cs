namespace TMConcept.Core.Plans;

/// <summary>
/// One part of the plan prompt's user text (code layout 2, report "concept-kod-duzeni-taramasi" B20: was one method): the video line, a
/// long video's part, the look, the reference's emphasis, the look's pitfalls, the scenes and the closing request. The parts come from DI,
/// are written in their <see cref="Order"/> and put one after the other (each ends its own lines); the text is the same, byte for byte, as
/// the one method wrote (plan prompt version <see cref="PlanPrompt.Version"/> unchanged).
/// </summary>
public interface IPlanUserSection
{
    /// <summary>Where the part stands in the user text (lower first).</summary>
    int Order { get; }

    /// <summary>The part's text for <paramref name="context"/>; empty = nothing here.</summary>
    string Text(PlanUserContext context);
}
