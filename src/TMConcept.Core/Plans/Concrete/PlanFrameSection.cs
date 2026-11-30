namespace TMConcept.Core.Plans;

/// <summary>
/// The plan prompt's frame part (0.1.71, report "concept-konu-istem-yatay" §5.2 D): the video's size and shape and how boxes, timelines and
/// map regions use it (<see cref="Frames.IFrameShape.PlanLine"/>). Until 0.1.70 the plan call never heard the frame, so a wide video's
/// diagrams and map regions were laid out for a tall one (an east-west map region stayed a thin strip). Says nothing when the frame is not known.
/// </summary>
public sealed class PlanFrameSection : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 15;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context) =>
        context.Frame is { } frame ? frame.Shape.PlanLine(frame) + "\n" : string.Empty;
}
