namespace TMConcept.Core.Speech;

/// <summary>
/// Everything a narration tempo means for a video, in one place (S6 of the code layout report, B16; before, eight <c>switch</c>es on
/// <see cref="NarrationTempo"/> in seven files): the silences a listener hears, the plan's targets, the music's tempo word and mood, the
/// transitions' energy, the camera's ease family, how far a scene change may move to a beat and how the plan prompt and the plan rule name it.
/// A new tempo is a new class (and a new value at the end of <see cref="NarrationTempo"/>), read through <see cref="ITempoCatalog"/>.
/// </summary>
public interface ITempoProfile
{
    /// <summary>The tempo this profile describes.</summary>
    NarrationTempo Kind { get; }

    /// <summary>The silence a listener hears between two sentences and between two scenes (0.1.62).</summary>
    NarrationPacing Heard { get; }

    /// <summary>The silences the program adds: <see cref="Heard"/> less the margins every trimmed clip keeps (never below zero).</summary>
    NarrationPacing Pacing { get; }

    /// <summary>What the tempo asks of the drawer's plan (F9, 0.1.42).</summary>
    TempoTarget Target { get; }

    /// <summary>The music tempo word of the tempo (<see cref="Music.MusicTags.Tempos"/>), used when the scenes' hints name none.</summary>
    string MusicTag { get; }

    /// <summary>The library mood a video at this tempo gets when the scenes' hints name none.</summary>
    string DefaultMood { get; }

    /// <summary>The energy of the scene transitions (F1, 0.1.42).</summary>
    Scenes.TransitionEnergy Energy { get; }

    /// <summary>The GSAP ease family of a reference video's camera moves going out (S1, 0.1.52: expo / power2 / sine).</summary>
    string EaseFamily { get; }

    /// <summary>The ease family of a reference video's camera moves going in and in-out (the tight tempo uses power3 there).</summary>
    string InEaseFamily { get; }

    /// <summary>How far, in seconds, a scene change may move to reach a music beat (0.1.45).</summary>
    double BeatTolerance { get; }

    /// <summary>The tempo's word in the plan prompt ("tight", "natural", "relaxed").</summary>
    string PromptWord { get; }

    /// <summary>How the plan rule names the tempo in a finding ("the tight tempo").</summary>
    string RuleName { get; }

    /// <summary>Whether the plan rule finds a plan with too few changes and camera moves (tight).</summary>
    bool ChecksTooFew { get; }

    /// <summary>Whether the plan rule finds a plan with too many changes (relaxed).</summary>
    bool ChecksTooMany { get; }

    /// <summary>Whether a still picture's slow zoom becomes a move in the film's direction (tight; the others keep the zoom).</summary>
    bool DriftsAlong { get; }
}
