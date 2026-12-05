using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Keys;
using TMConcept.Core.Localization;
using TMConcept.Core.Models;
using TMConcept.Core.Notifications;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Templates;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.Notifications;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;
using TMConcept.Storage.Stores;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The image engines and the graphics cards (0.1.88, big classes 3: was part of DesktopServices.Build): the online image engines, the local
/// image store and engine, the card detector, the acceleration settings and Engines' module.
/// </summary>
public sealed class ImagesModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<Core.Images.IImageEngine, Providers.Images.FalImageEngine>();
        services.AddSingleton<Core.Images.IImageEngine, Providers.Images.OpenAIImageEngine>();
        services.AddSingleton<Core.Images.IImageEngine, Providers.Images.ZaiImageEngine>();
        // 0.1.17: image model weights (several GB each) come through the downloader that retries and resumes a broken transfer.
        services.AddSingleton<Engines.Tools.ResumingDownloader>();
        services.AddSingleton(s => new Engines.Images.LocalImageStore(s.GetRequiredService<Core.Paths.IAppPaths>(), s.GetRequiredService<Engines.Tools.ResumingDownloader>(),
            s.GetRequiredService<ILogger<Engines.Images.LocalImageStore>>()));
        services.AddSingleton<Core.Hardware.ISystemMemory, Engines.Hardware.SystemMemory>();
        services.AddSingleton<Core.Images.IImageEngine, Engines.Images.SdCppImageEngine>();
        // Package A (graphics cards, image builds): the card detector (its sources come from the OS module), the Image acceleration setting
        // of preferences.json and the image build choice the image engine and the stable-diffusion.cpp component share.
        services.AddSingleton<Engines.Hardware.IComputeRuntimeProbe, Engines.Hardware.NativeRuntimeProbe>();
        services.AddSingleton<Core.Hardware.IGpuInfo, Engines.Hardware.GpuDetector>();
        services.AddSingleton<PreferencesImageAcceleration>();
        services.AddSingleton<Core.Hardware.IImageAccelerationSetting>(s => s.GetRequiredService<PreferencesImageAcceleration>());
        services.AddSingleton<IImageAccelerationChoice>(s => s.GetRequiredService<PreferencesImageAcceleration>());
        services.AddSingleton<PreferencesOcrAcceleration>();
        services.AddSingleton<Core.Hardware.IOcrAccelerationSetting>(s => s.GetRequiredService<PreferencesOcrAcceleration>());
        services.AddSingleton<IOcrAccelerationChoice>(s => s.GetRequiredService<PreferencesOcrAcceleration>());
        new Engines.Composition.EnginesModule().Register(services); // 0.1.84: the image builds and catalog, PCI vendors, engine helpers, Ollama unpacking
        services.AddSingleton<Catalog.IHardwareSnapshotProvider, Catalog.HardwareSnapshotProvider>();
    }
}
