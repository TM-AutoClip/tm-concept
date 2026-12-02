using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Desktop.Composition;

/// <summary>Registers the services of Core's video path (code layout 2: one module instead of more lines in the app's container list).</summary>
public interface IVideoPathModule
{
    /// <summary>Adds the video path's services to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
