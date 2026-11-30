namespace TMConcept.Core.Scenes;

/// <summary>The limits of a concept's scenes (<see cref="ISceneFormat"/>; the concept answer reader cuts its fields to them too).</summary>
public static class SceneLimits
{
    /// <summary>
    /// Most scenes in one video (release 4: 80; a 15-minute video aims at 50 scenes, <see cref="Lengths.LongVideo"/>, and a hand-edited one may
    /// have more; 40 cut a long script).
    /// </summary>
    public const int MaxScenes = 80;

    /// <summary>Longest narration of one scene.</summary>
    public const int MaxNarration = 2000;

    /// <summary>Longest visual description.</summary>
    public const int MaxVisual = 600;
}
