using Microsoft.Extensions.DependencyInjection;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The composition root (0.1.88, big classes 3: was the static DesktopServices): builds the app's container from its modules
/// (<see cref="IServiceModule"/>). Lists (pages, settings sections, providers, engines) come from there.
/// </summary>
public interface IAppContainer
{
    /// <summary>Builds the service provider with this computer's services (<see cref="IOsModules.Current"/>).</summary>
    ServiceProvider Build(AppPaths paths, Action<IServiceCollection>? overrides = null);

    /// <summary>Builds the service provider with <paramref name="os"/>'s services (the tests validate every system's, 0.1.78).</summary>
    ServiceProvider Build(AppPaths paths, IOsModule os, Action<IServiceCollection>? overrides);
}
