namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderInput"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderInput
{
    /// <summary>Width in pixels.</summary>
    int Width { get; }

    /// <summary>Height in pixels.</summary>
    int Height { get; }

    /// <summary>Frames per second.</summary>
    int Fps { get; }

    /// <summary>Total frames.</summary>
    int TotalFrames { get; }

    /// <summary>Duration in seconds.</summary>
    double DurationSeconds { get; }

    /// <summary>Content language (ISO code).</summary>
    string Language { get; }

    /// <summary>Title.</summary>
    string Title { get; }

    /// <summary>Colors.</summary>
    RenderTheme Theme { get; }

    /// <summary>The template resolved for the code (<see cref="RenderStyleBuilder"/>); <c>null</c> for a video made before templates, and then left out of the file, so its input.json stays as it was.</summary>
    RenderStyle? Style { get; }

    /// <summary>Scenes.</summary>
    List<RenderScene> Scenes { get; }
}
