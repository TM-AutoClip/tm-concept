using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// One area's registrations in the app's container (0.1.88, big classes 3: the 781-line DesktopServices became one module per area; the
/// container builder runs them in their order, so every list keeps the order of its registrations). A new area is a new module.
/// </summary>
public interface IServiceModule
{
    /// <summary>Adds the area's services to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
