namespace TMConcept.Core.Plans;

/// <summary>
/// Release 4: one call per part of a long video; the part's scenes are numbered from 1, so the answer and its checks stay the same. Nothing
/// for a video planned in one call.
/// </summary>
public sealed class PlanUserPartSection : PlanUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 20;

    /// <inheritdoc />
    protected override string Write(PlanUserContext context)
    {
        if (context.Part is not { Parts: > 1 } part)
        {
            return string.Empty;
        }

        return string.Create(C, $"Part {part.Number} of {part.Parts}: these are scenes {part.First}-{part.Last} of the film's {part.Total}, numbered 1-{part.Count} here. ")
            + (part.Number == 1 ? "The film opens here" : "The film began before this part (no opening title)")
            + (part.Number == part.Parts ? " and ends with this part.\n" : " and goes on after it (no closing scene).\n");
    }
}
