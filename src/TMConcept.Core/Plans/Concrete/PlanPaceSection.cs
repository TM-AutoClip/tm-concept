using System.Text;
using TMConcept.Core.Scenes;

namespace TMConcept.Core.Plans;

/// <summary>
/// The plan prompt's transitions, eases and targets of the tempo in effect (F1, F9, 0.1.42): the catalog's transitions of the tempo's energy
/// (a style with families offers only those of them that fit, F13), the tempo's word, its beat and camera targets only when the motion does
/// not contradict them (<see cref="Styles.IMotionProfile.AllowsTargetsOf"/>) and the camera's eases (a reference video's when there is one).
/// </summary>
public sealed class PlanPaceSection(ITransitionCatalog transitions) : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 30;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context)
    {
        var tempo = context.Tempo;
        var reference = context.Target;
        var energy = tempo.Energy;
        var own = transitions.StyleFamilies(context.StyleFamilies, energy);
        var family = own.Count > 0 ? own : null;
        var names = family is null ? transitions.Names(energy) : family.SelectMany(transitions.Names).ToList();
        var target = reference ?? tempo.Target;
        var text = new StringBuilder();
        text.Append(C, $"Transitions: every scene after the first starts with a \"transition\", one of: {string.Join(", ", names)}");
        text.Append(family is null ? ". Vary them with the story" : ". This look uses only these");
        text.Append("; slide, push and wipe move one way: the way a scene leaves is the way the next one enters, so the whole film keeps one");
        text.Append(" direction (left unless the story moves another way). \"\" for the first scene.\n");
        text.Append(C, $"Tempo: {tempo.PromptWord}{(reference is null ? string.Empty : ", measured from a reference video")}. ");
        if (context.Motion.AllowsTargetsOf(tempo))
        {
            text.Append(C, $"Something new (a camera move or an action) about {target.BeatsPer10Seconds:0.#} times every 10 seconds; a camera move");
            text.Append(C, $" on about {target.CameraShare * 10:0} of 10 beats; ");
        }

        text.Append(C, $"Camera eases mostly {string.Join(" or ", target.Eases)}");
        text.Append(C, $" (allowed: {string.Join(", ", PlanEases.All)}).\n");
        return text.ToString();
    }
}
