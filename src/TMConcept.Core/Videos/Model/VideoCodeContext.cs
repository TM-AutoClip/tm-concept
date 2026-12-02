using TMConcept.Core.Engines;

namespace TMConcept.Core.Videos;

/// <summary>
/// What the parts of the video code prompt's system text are written for (code layout 2: the parts of <see cref="VideoCodePrompt"/> read it).
/// </summary>
/// <param name="Engine">The engine the code is written for.</param>
/// <param name="Mode">The engine's code mode for this model (<see cref="IVideoEngine.CodeMode"/>).</param>
/// <param name="Local">Whether the model runs on this computer.</param>
/// <param name="Subtitles">Whether subtitles are burned in after the render (the template's choice when there is one).</param>
/// <param name="Style">The video's template; null for a video made before templates.</param>
/// <param name="Template">The template block with its line end; empty without a template.</param>
public sealed record VideoCodeContext(IVideoEngine Engine, EngineCodeMode Mode, bool Local, bool Subtitles, Styles.IVideoSettings? Style, string Template)
    : IVideoCodeContext;
