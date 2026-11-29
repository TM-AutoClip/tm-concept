namespace TMConcept.Core.Styles;

/// <summary>
/// Everything a motion intensity means for a video, in one place (S6 of the code layout report, B16; before, <c>switch</c>es on
/// <see cref="MotionIntensity"/> in four files): its render token, its paragraph of the plan prompt, its words in the video code prompt and
/// the tempo whose targets it contradicts. A new motion is a new class (and a new value at the end of <see cref="MotionIntensity"/>), read
/// through <see cref="IMotionCatalog"/>.
/// </summary>
public interface IMotionProfile
{
    /// <summary>The motion this profile describes.</summary>
    MotionIntensity Kind { get; }

    /// <summary>The token the code and the app's helpers read (<see cref="Render.RenderStyle.Motion"/>: "calm", "normal", "lively").</summary>
    string Token { get; }

    /// <summary>The motion's paragraph of the app drawer's plan prompt (ends with an empty line).</summary>
    string PlanText { get; }

    /// <summary>The motion's words in the video code prompt ("a steady, unhurried pace").</summary>
    string CodeWords { get; }

    /// <summary>
    /// Whether the beat and camera targets of <paramref name="tempo"/> are asked for and checked with this motion (F9, 0.1.42): a calm motion
    /// asks for one or two beats per scene and few camera moves, so it contradicts a tight tempo; a lively one asks for a beat on every
    /// sentence, so it contradicts a relaxed one. The motion wins, otherwise every such video would pay a repair it cannot pass.
    /// </summary>
    bool AllowsTargetsOf(Speech.ITempoProfile tempo);
}
