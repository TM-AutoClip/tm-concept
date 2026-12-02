using Microsoft.Extensions.DependencyInjection;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The composition root (0.1.88, big classes 3: was the static DesktopServices, 781 lines): the app's container is built from one module per
/// area, in this order (the order of every list of registrations, such as the component sources or the video steps, is the order the modules
/// and their lines give, exactly as before the split), then the caller's overrides, then the view locator from every view registration.
/// </summary>
public sealed class AppContainer(IOsModules systems) : IAppContainer
{
    /// <inheritdoc />
    public ServiceProvider Build(AppPaths paths, Action<IServiceCollection>? overrides = null) => Build(paths, systems.Current, overrides);

    /// <inheritdoc />
    public ServiceProvider Build(AppPaths paths, IOsModule os, Action<IServiceCollection>? overrides)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(os);
        var services = new ServiceCollection();
        foreach (var module in Modules(paths, os))
        {
            module.Register(services);
        }

        overrides?.Invoke(services);
        services.AddSingleton<IViewLocator>(s =>
        {
            var locator = new ViewLocator(s.GetRequiredService<Core.Diagnostics.IStepTimer>());
            foreach (var registration in s.GetServices<IViewRegistration>())
            {
                registration.Register(locator);
            }

            return locator;
        });
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    /// <summary>The modules in the order of their registrations.</summary>
    private static IReadOnlyList<IServiceModule> Modules(AppPaths paths, IOsModule os) =>
    [
        new AppBaseModule(paths, os),
        new StorageServicesModule(os),
        new ProviderModule(),
        new MediaModule(),
        new PromptCatalogsModule(),
        new SceneStylesModule(),
        new VideoPathModule(), // code layout 2: the video path's parts and services
        new CoreServicesModule(), // code layout 3: the rest of Core's services (deletes, documents, former statics)
        new MusicModule(),
        new RecognitionModule(),
        new VideoStylesModule(),
        new VideoAssemblyModule(), // 0.1.88: the video assembler's parts
        new VideoStepsModule(),
        new SpeechServicesModule(paths),
        new ImagesModule(),
        new LocalModelsModule(),
        new ComponentsModule(paths),
        new DocumentsModule(),
        new ResearchModule(),
        new DesktopShellModule(),
        new PagesModule(),
    ];
}
