using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>The app's own animation (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>).</summary>
public sealed class AppAnimation(IVideoCodeWriter writer, ILogger<AppAnimation> logger) : IAppAnimation
{
    /// <inheritdoc />
    public EngineRenderRequest? Write(IVideoEngine engine, EngineRenderRequest request, IVideoSettings? style)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            return writer.Write(engine, request with { Code = engine.FallbackCode }, style);
        }
        catch (EngineException ex) when (ex.Code == "check")
        {
            logger.LogError("The app's own video code did not pass the check either: {Findings}", string.Join(" · ", ex.Findings.Take(4)));
            return null;
        }
    }

    /// <inheritdoc />
    public async Task RenderAsync(IVideoEngine engine, EngineRenderRequest request, IProgress<EngineEvent> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(engine);
        try
        {
            await engine.RenderAsync(request, progress, cancellationToken).ConfigureAwait(false);
        }
        catch (EngineException ex)
        {
            throw new VideoException("Render failed: " + ex.Message, ex) { Code = ex.Code == "check" ? "code" : "render" };
        }
    }
}
