using TMConcept.Core.Render;

namespace TMConcept.Core.Engines;

/// <summary>The read side of <see cref="EngineRenderRequest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IEngineRenderRequest
{
    /// <summary>See <see cref="EngineRenderRequest.Folder"/>.</summary>
    string Folder { get; }

    /// <summary>See <see cref="EngineRenderRequest.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="EngineRenderRequest.Input"/>.</summary>
    RenderInput Input { get; }

    /// <summary>See <see cref="EngineRenderRequest.Output"/>.</summary>
    string Output { get; }

    /// <summary>See <see cref="EngineRenderRequest.Workers"/>.</summary>
    int Workers { get; }

    /// <summary>
    /// How the code was written (1 Dec 2026 review): the check refuses a file of the strict mode that is not only the template call
    /// (<see cref="IEngineCodeCheck.Check(IEngineDialect, string?, EngineCodeMode)"/>). Free code unless the video's options say otherwise.
    /// </summary>
    EngineCodeMode Mode { get; }
}
