using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Desktop.Composition;

/// <summary>Registers the services code layout 3 made of the rest of Core (one module instead of more lines in the app's container list).</summary>
public interface ICoreServicesModule
{
    /// <summary>Adds the services to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
