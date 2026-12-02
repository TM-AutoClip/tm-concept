namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderSceneSource"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderSceneSource
{
    /// <summary>See <see cref="RenderSceneSource.Visual"/>.</summary>
    string Visual { get; }

    /// <summary>See <see cref="RenderSceneSource.Caption"/>.</summary>
    string Caption { get; }

    /// <summary>See <see cref="RenderSceneSource.Image"/>.</summary>
    string Image { get; }

    /// <summary>See <see cref="RenderSceneSource.AudioMs"/>.</summary>
    long AudioMs { get; }

    /// <summary>See <see cref="RenderSceneSource.Transition"/>.</summary>
    string Transition { get; }
}
