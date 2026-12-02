using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Desktop.Composition;

/// <summary>Registers the video page's parts (0.1.88, big classes 1: one module instead of more lines in the app's container list).</summary>
public interface IVideoPageModule
{
    /// <summary>Adds the video page's parts to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
