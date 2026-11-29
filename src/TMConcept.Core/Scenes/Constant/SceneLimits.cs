namespace TMConcept.Core.Scenes;

/// <summary>The limits of a concept's scenes (<see cref="ISceneFormat"/>; the concept answer reader cuts its fields to them too).</summary>
public static class SceneLimits
{
    /// <summary>Most scenes in one video.</summary>
    public const int MaxScenes = 40;

    /// <summary>Longest narration of one scene.</summary>
    public const int MaxNarration = 2000;

    /// <summary>Longest visual description.</summary>
    public const int MaxVisual = 600;
}
