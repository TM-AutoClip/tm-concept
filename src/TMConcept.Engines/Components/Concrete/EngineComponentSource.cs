using Microsoft.Extensions.Logging;
using TMConcept.Core.Components;
using TMConcept.Core.Engines;
using TMConcept.Core.Processes;
using TMConcept.Core.Tools;
using TMConcept.Engines.Engines;
using TMConcept.Engines.Images;
using TMConcept.Engines.Tools;

namespace TMConcept.Engines.Components;

/// <summary>The components of this project: Node.js, ffmpeg, the local voice's libraries, uv (the Python voices' installer), the engines and their browser, stable-diffusion.cpp and the local image models.</summary>
public sealed class EngineComponentSource(IToolInstaller installer, IEnumerable<IVideoEngine> engines, IChromeLocator chrome, LocalImageStore images,
    IImageBackendSelector backends, IProcessRunner runner, ILoggerFactory loggers, ILocalImageCatalog catalog) : IComponentSource
{
    private readonly Lazy<IReadOnlyList<IComponent>> _components = new(() =>
    {
        // The image models wait for the stable-diffusion.cpp build of the current setting (the same component object).
        var imageRuntime = new ImageRuntimeComponent(installer, backends);
        return
        [
            new NodeComponent(installer, runner, loggers.CreateLogger<NodeComponent>()),
            new ToolComponent(installer, ComponentCodes.Ffmpeg, "ffmpeg", [ToolKind.Ffmpeg], []),
            new ToolComponent(installer, ComponentCodes.SpeechRuntime, "sherpa-onnx", [ToolKind.SpeechRuntime], []),
            new ToolComponent(installer, ComponentCodes.Uv, "uv", [ToolKind.Uv], []),
            .. engines.OrderBy(e => e.Kind).Select(e => new EngineComponent(e)),
            new BrowserComponent(chrome),
            imageRuntime,
            .. catalog.All.Select(m => new ImageModelComponent(m, images, imageRuntime)),
        ];
    });

    /// <inheritdoc />
    public IReadOnlyList<IComponent> Components => _components.Value;
}
