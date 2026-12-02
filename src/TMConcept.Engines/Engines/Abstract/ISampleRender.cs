using TMConcept.Core.Engines;

namespace TMConcept.Engines.Engines;

/// <summary>Renders the fixed sample video of an engine (no model, no network).</summary>
public interface ISampleRender
{
    /// <summary>Whether a sample is being rendered.</summary>
    bool Busy { get; }

    /// <summary>Renders the sample with <paramref name="engine"/>; returns the video file.</summary>
    Task<string> RenderAsync(IVideoEngine engine, IProgress<EngineEvent>? progress, CancellationToken cancellationToken);
}
