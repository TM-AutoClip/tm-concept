using TMConcept.Core.Engines;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The app's own animation (<see cref="IVideoEngine.FallbackCode"/>; 0.1.88, big classes 3: a part of the video assembly, was in
/// <see cref="VideoAssembler"/>): written in place of a model's code that failed, and rendered without a repair.
/// </summary>
public interface IAppAnimation
{
    /// <summary>The project written with the engine's own code; null when even that does not pass.</summary>
    EngineRenderRequest? Write(IVideoEngine engine, EngineRenderRequest request, IVideoSettings? style);

    /// <summary>Renders the app's own animation (no repair: the app's code is not sent to a model).</summary>
    Task RenderAsync(IVideoEngine engine, EngineRenderRequest request, IProgress<EngineEvent> progress, CancellationToken cancellationToken);
}
