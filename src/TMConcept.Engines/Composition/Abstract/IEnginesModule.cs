using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Engines.Composition;

/// <summary>
/// The engines project's own services for the app's container (0.1.84): what only the engines know how to put together (one class per
/// stable-diffusion.cpp build, the local image catalog and its parts, the helpers of the video engines, the Ollama unpacking rules) is
/// registered here, so the app's composition does not list the engines' internals.
/// </summary>
public interface IEnginesModule
{
    /// <summary>Adds the engines' services to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
