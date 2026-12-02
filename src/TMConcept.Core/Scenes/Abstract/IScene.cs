namespace TMConcept.Core.Scenes;

/// <summary>The read side of <see cref="Scene"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScene
{
    /// <summary>See <see cref="Scene.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="Scene.Visual"/>.</summary>
    string Visual { get; }

    /// <summary>See <see cref="Scene.Narration"/>.</summary>
    string Narration { get; }

    /// <summary>How the scene begins (empty = no placeholder; the first scene never has one).</summary>
    string Transition { get; }
}
