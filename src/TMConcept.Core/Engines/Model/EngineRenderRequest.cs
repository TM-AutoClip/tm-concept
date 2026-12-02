using TMConcept.Core.Render;

namespace TMConcept.Core.Engines;

/// <summary>A render: work folder (everything is written only inside it), the model's code, the input, the output file and the workers.</summary>
public sealed record EngineRenderRequest(string Folder, string Code, RenderInput Input, string Output, int Workers) : IEngineRenderRequest
{
    /// <summary>
    /// How the code was written (1 Dec 2026 review): the check refuses a file of the strict mode that is not only the template call
    /// (<see cref="IEngineCodeCheck.Check(IEngineDialect, string?, EngineCodeMode)"/>). Free code unless the video's options say otherwise.
    /// </summary>
    public EngineCodeMode Mode { get; init; }
}
