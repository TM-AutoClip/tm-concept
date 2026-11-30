namespace TMConcept.Core.Plans;

/// <summary>
/// The plan prompt's length part (release 4, report "concept-konu-istem-yatay" §5.2 B): a long video is planned in parts with the same
/// system text, so this part tells every part how the whole film holds together (one visual language, chapter title cards, no long runs of
/// one base, the camera's pace per chapter; <see cref="Lengths.IVideoLength.PlanLine"/>). Says nothing for a short video or an unknown
/// length, so a short video's system text is the same as before.
/// </summary>
public sealed class PlanLengthSection : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 16;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context) =>
        context.Length?.PlanLine(context.Seconds) is { Length: > 0 } line ? line + "\n" : string.Empty;
}
