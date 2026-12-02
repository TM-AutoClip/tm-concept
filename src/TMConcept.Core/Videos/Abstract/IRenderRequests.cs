using TMConcept.Core.Engines;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The render requests of a video run (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>): one place
/// that sets the render workers, and the input made ready for code a model wrote.
/// </summary>
public interface IRenderRequests
{
    /// <summary>A render request of <paramref name="code"/> in <paramref name="project"/> for <paramref name="input"/> into <paramref name="output"/>.</summary>
    EngineRenderRequest Create(string project, string code, RenderInput input, string output);

    /// <summary>
    /// Takes the finishing layer (F12, 0.1.43) out of an input whose scenes are drawn by code a model wrote: only the app's drawer
    /// (<c>plan.js</c>) draws it, the model's code would only see an unknown field.
    /// </summary>
    void DropFinish(RenderInput input);
}
