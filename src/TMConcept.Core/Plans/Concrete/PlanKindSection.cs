namespace TMConcept.Core.Plans;

/// <summary>
/// The plan prompt's content kind part (0.1.72, report "concept-konu-istem-yatay" §4): the profile's kind tells what a scene of this channel
/// draws best (History: maps of the past with pins and paths, never today's country; Science: labelled processes; Mystery: a case board…).
/// The lines are the kind's (<see cref="ContentKinds.IContentKind"/>, <see cref="PlanPromptContext.KindLines"/>); says nothing without them.
/// </summary>
public sealed class PlanKindSection : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 17;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context) => context.KindLines.Length > 0 ? context.KindLines + "\n" : string.Empty;
}
