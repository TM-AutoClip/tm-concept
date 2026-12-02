namespace TMConcept.Core.Plans;

/// <summary>
/// S1 (0.1.52): the reference video's emphasis moments, by scene; not for a single scene asked again (it has no place in the whole), nothing
/// without a reference.
/// </summary>
public sealed class PlanUserReferenceSection(References.IReferenceTempoMapper references) : PlanUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 40;

    /// <inheritdoc />
    protected override string Write(PlanUserContext context) =>
        context.Scenes.Count > 1 && references.PlanText(context.Style, [.. context.Scenes.Select(s => s.Seconds)]) is { Length: > 0 } reference
            ? reference + "\n"
            : string.Empty;
}
