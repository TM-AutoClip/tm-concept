namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="SceneFrameScore"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ISceneFrameScore
{
    /// <summary>See <see cref="SceneFrameScore.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="SceneFrameScore.Deviation"/>.</summary>
    double Deviation { get; }

    /// <summary>See <see cref="SceneFrameScore.Resemblance"/>.</summary>
    double? Resemblance { get; }

    /// <summary>See <see cref="SceneFrameScore.Uniform"/>.</summary>
    bool Uniform { get; }

    /// <summary>Whether the scene failed the check.</summary>
    bool Failed { get; }

    /// <summary>The finding in English (log and error text).</summary>
    string Finding { get; }
}
