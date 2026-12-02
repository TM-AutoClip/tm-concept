using TMConcept.Core.Styles;

namespace TMConcept.Core.Plans;

/// <summary>
/// The look of the video for the plan (colours and labels follow it): the snapshot's style, or for a look chosen per video the chosen words
/// (the app's flat look before any choice); then, since 28 Nov 2026, how a storytelling style adapts the scenes
/// (<see cref="DrawStyleDefinition.SceneGuidance"/>: the stick-figure narrator acts every line out), as concepts are written for no style.
/// </summary>
public sealed class PlanUserLookSection : PlanUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 30;

    /// <inheritdoc />
    protected override string Write(PlanUserContext context)
    {
        var text = "Look: " + Look(context.Look) + "\n";
        return context.Look.SceneGuidance is { Length: > 0 } guidance ? text + "Adapt the scenes to this look: " + guidance + "\n" : text;
    }

    private static string Look(EffectiveLook look)
    {
        if (look.ModelChooses)
        {
            return look.Words.Length > 0 ? Core.Text.TextClean.OneLine(look.Words, 200) : "the app's flat explainer look";
        }

        return look.Style.ImagePrompt;
    }
}
