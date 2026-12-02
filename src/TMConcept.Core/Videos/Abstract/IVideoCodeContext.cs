using TMConcept.Core.Engines;

namespace TMConcept.Core.Videos;

/// <summary>What the parts of the video code prompt's system text are written for (<see cref="VideoCodeContext"/>).</summary>
public interface IVideoCodeContext
{
    /// <summary>The engine the code is written for.</summary>
    IVideoEngine Engine { get; }

    /// <summary>The engine's code mode for this model (free code or the strict templates).</summary>
    EngineCodeMode Mode { get; }

    /// <summary>Whether the model runs on this computer.</summary>
    bool Local { get; }

    /// <summary>Whether subtitles are burned in after the render.</summary>
    bool Subtitles { get; }

    /// <summary>The video's template; null for a video made before templates.</summary>
    Styles.IVideoSettings? Style { get; }

    /// <summary>The template block with its line end; empty without a template.</summary>
    string Template { get; }
}
