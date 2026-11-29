using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>Puts new plans into the noted scenes of a drawn video (the scene fix, the careful quality mode's repairs).</summary>
public interface IScenePlanUpdater
{
    /// <summary>
    /// The scenes of <paramref name="timed"/> named by <paramref name="items"/> take their plans: cleaned, the scene's transition, drift and
    /// music hint kept, the beats timed from the spoken sentences (<paramref name="spans"/>, per scene). Nothing for no items.
    /// </summary>
    void Apply(RenderInput timed, IReadOnlyList<PlanItem> items, IReadOnlyList<IReadOnlyList<SpeechSpan>?> spans);
}
