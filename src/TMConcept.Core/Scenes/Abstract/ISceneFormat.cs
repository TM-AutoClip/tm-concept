namespace TMConcept.Core.Scenes;

/// <summary>
/// The scene format of a concept's script (S6 of the code layout report, B20): what a scene line is, how a script splits into scenes and the
/// deterministic check of its scenes. The concept writer, the concept pages, the estimate and the video read a script only through it, so a
/// new scene schema changes one class.
/// </summary>
public interface ISceneFormat
{
    /// <summary>Whether a line is only a scene description ("[on screen: …]" / "[ekranda: …]"), not only placeholders.</summary>
    bool IsSceneLine(string? line);

    /// <summary>The scenes of <paramref name="content"/> and what makes it unusable (empty, no narration, too many scenes).</summary>
    SceneSplit Split(string? content);

    /// <summary>
    /// The findings of <paramref name="content"/> (empty = passed) for a video of <paramref name="seconds"/> in <paramref name="language"/>
    /// (20 Nov 2026; a small local model wrote a whole concept without one scene line and the video showed nothing but a coloured background):
    /// at least <see cref="Concepts.ConceptSceneCheck.Minimum"/> scenes, every scene says what is on screen, and no scene's narration runs
    /// longer than the length's <see cref="Lengths.IVideoLength.MaxSceneSeconds"/> (release 4: the length of <paramref name="seconds"/>, a long
    /// video allows longer scenes). A concept made by hand or edited later is judged exactly like a generated one. No model call.
    /// </summary>
    IReadOnlyList<Concepts.SceneProblem> Check(string? content, string language, int seconds);
}
