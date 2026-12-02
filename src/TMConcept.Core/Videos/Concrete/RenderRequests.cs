using TMConcept.Core.Engines;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>The render requests of a video run (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>).</summary>
public sealed class RenderRequests : IRenderRequests
{
    /// <inheritdoc />
    public EngineRenderRequest Create(string project, string code, RenderInput input, string output) =>
        new(project, code, input, output, Workers());

    /// <inheritdoc />
    public void DropFinish(RenderInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Style is { } style)
        {
            style.Finish = null;
        }
    }

    /// <summary>Render workers: cores − 2 (at least 1).</summary>
    private static int Workers() => Math.Clamp(Environment.ProcessorCount - 2, 1, 8);
}
