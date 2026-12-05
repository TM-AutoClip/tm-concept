using Microsoft.Extensions.DependencyInjection;
using TMConcept.Engines.AppOllama;
using TMConcept.Engines.Engines;
using TMConcept.Engines.Hardware;
using TMConcept.Engines.Images;

namespace TMConcept.Engines.Composition;

/// <summary>
/// Registers the services the code layout of 0.1.84 made out of the engines' static classes: one class per stable-diffusion.cpp build
/// (<see cref="IImageBackend"/>; the selector checks that every build is there exactly once) and the selector, the local image catalog
/// (built-in models + the repository's, one list for the app), the memory planner, the PNG check and the cover's text layer (plan 0.1.93), the PCI vendor table, the video
/// engines' template helpers and texture layer, and the Ollama package's backend rules and <c>.tar.zst</c> unpacking. The app registers the
/// engines, components and hardware sources themselves.
/// </summary>
public sealed class EnginesModule : IEnginesModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IImageBackend, CudaImageBackend>();
        services.AddSingleton<IImageBackend, VulkanImageBackend>();
        services.AddSingleton<IImageBackend, CpuImageBackend>();
        services.AddSingleton<ImageBackendSelector>();
        services.AddSingleton<IImageBackendSelector>(s => s.GetRequiredService<ImageBackendSelector>());
        services.AddSingleton<IBuiltInImageModels, LocalImageModels>();
        services.AddSingleton<ILocalImageCatalog, LocalImageCatalog>();
        services.AddSingleton<IImageMemoryPlanner, ImageMemoryPlanner>();
        services.AddSingleton<IPngImage, PngImage>();
        services.AddSingleton<Core.Images.ITextLayerRenderer, SkiaTextLayerRenderer>();
        services.AddSingleton<IPciVendors, PciVendors>();
        services.AddSingleton<ITemplateHelpers, TemplateHelpers>();
        services.AddSingleton<IStyleTextureCss, StyleTextureCss>();
        services.AddSingleton<IAppOllamaBackends, AppOllamaBackends>();
        services.AddSingleton<IZstdTarExtractor, ZstdTarExtractor>();
    }
}
