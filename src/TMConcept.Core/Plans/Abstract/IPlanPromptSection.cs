namespace TMConcept.Core.Plans;

/// <summary>
/// One part of the plan prompt's system text (S6 of the code layout report, B20; before, one static method that appended every part): the
/// bases and actions, the motion, the transitions and tempo, the music hint and the answer format. The parts come from DI and are joined by
/// their <see cref="Order"/>; a new instruction (a scene layout, an effect) is a new part.
/// </summary>
public interface IPlanPromptSection
{
    /// <summary>Where the part stands in the system text (lower first).</summary>
    int Order { get; }

    /// <summary>The part's text for <paramref name="context"/> (lines end with a line break); empty = the part says nothing here.</summary>
    string Text(PlanPromptContext context);
}
