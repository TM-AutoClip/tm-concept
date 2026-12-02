namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderScene"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderScene
{
    /// <summary>Scene number (1-based).</summary>
    int Number { get; }

    /// <summary>First frame.</summary>
    int StartFrame { get; }

    /// <summary>Number of frames.</summary>
    int FrameCount { get; }

    /// <summary>Start in seconds.</summary>
    double StartSeconds { get; }

    /// <summary>Duration in seconds.</summary>
    double DurationSeconds { get; }

    /// <summary>What is shown (the scene line of the concept).</summary>
    string Visual { get; }

    /// <summary>What is said (narration = caption text).</summary>
    string Caption { get; }

    /// <summary>Image of the scene, relative to the work folder (<c>images/3.png</c>); empty when none.</summary>
    string Image { get; }

    /// <summary>How the scene begins (<see cref="Scenes.SceneTransitions"/>): empty, <c>cut</c> (a hard cut: the code animates no transition into it) or <c>fade</c> (ffmpeg fades through black at its start after the render).</summary>
    string Transition { get; }

    /// <summary>The scene's plan for the app's drawer (0.1.33, <see cref="Plans.RenderPlan"/>); null when a model writes the video code (and then not written into the input at all).</summary>
    Plans.RenderPlan? Plan { get; }
}
