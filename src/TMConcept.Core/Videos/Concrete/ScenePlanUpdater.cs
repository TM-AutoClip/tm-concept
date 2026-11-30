using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>
/// The noted scenes of a drawn video take the answer's plans: cleaned like every plan (<see cref="IPlanReader.Clean"/>), the kept motion,
/// timed from their sentences. Used by the scene fix and by the careful quality mode's repaired scenes (0.1.50, <see cref="QualityStep"/>).
/// A DI service since S6 of the code layout report (before, a static method of the scene fix that read the plans statically).
/// </summary>
public sealed class ScenePlanUpdater(IPlanReader reader) : IScenePlanUpdater
{
    /// <inheritdoc />
    public void Apply(RenderInput timed, IReadOnlyList<PlanItem> items, IReadOnlyList<IReadOnlyList<SpeechSpan>?> spans)
    {
        ArgumentNullException.ThrowIfNull(timed);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(spans);
        if (items.Count == 0)
        {
            return;
        }

        var sentences = timed.Scenes.Select((s, i) => PlanTiming.Sentences(s.Caption, spans.ElementAtOrDefault(i)).Count).ToList();
        var cleaned = reader.Clean(items, sentences, timed.Scenes.Select(s => s.Image.Length > 0).ToList(), Frames.SubtitleBand.TextTop(timed.Width, timed.Height));
        foreach (var item in items)
        {
            var i = item.Scene - 1;
            if (i < 0 || i >= timed.Scenes.Count)
            {
                continue;
            }

            var scene = timed.Scenes[i];
            var plan = cleaned[i].Plan;
            if (scene.Plan is { } kept)
            {
                // How the scene comes in and drifts stays as it was (the film's motion is not the note's subject).
                plan.Transition = kept.Transition;
                plan.TransitionSeconds = kept.TransitionSeconds;
                plan.Drift = kept.Drift;
                plan.Music = kept.Music;
            }

            var sceneSpans = spans.ElementAtOrDefault(i);
            PlanTiming.Apply(plan, scene.StartSeconds, scene.DurationSeconds,
                PlanTiming.Starts(PlanTiming.Sentences(scene.Caption, sceneSpans), sceneSpans, scene.DurationSeconds));
            scene.Plan = plan;
        }
    }
}
