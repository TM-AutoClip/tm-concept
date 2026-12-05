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
/// Every model as an IModel (0.1.17) and the one graphics card coordinator, the memory checks (0.1.18), the local model sources, the tool
/// installer and the video engines (0.1.88, big classes 3: was part of DesktopServices.Build).
/// </summary>
public sealed class LocalModelsModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // 0.1.17 (one pipeline, local and online models mixed): every model is an IModel; a local one on the graphics card is used only inside
        // a lease of the one coordinator, which unloads the previous model and measures the free memory first.
        services.AddSingleton<Core.Hardware.IVramProbe, Engines.Hardware.VramProbe>();
        // 0.1.18: every handover checks the memory first (3 s after an unload, again 2.5 s later, then the user's Retry / Cancel question).
        services.AddSingleton(MemoryWaitOptions.Default);
        services.AddSingleton<IMemoryShortfallHandler, Dialogs.MemoryShortfallDialog>();
        services.AddSingleton<IMemoryNotices, Memory.MemoryNoticeLog>();
        services.AddSingleton<Memory.IMemoryRelease, Memory.MemoryRelease>();
        services.AddSingleton<IMemoryWaiter, MemoryWaiter>();
        services.AddSingleton<IModelDirectory, ModelDirectory>();
        services.AddSingleton<IGpuCoordinator, GpuCoordinator>();
        services.AddSingleton<ILocalModelSource, Engines.Images.SdCppModelSource>();
        // The Python voices' source comes first: the speech worker's source takes every other local voice.
        services.AddSingleton<ILocalModelSource, Speech.Python.PythonModelSource>();
        services.AddSingleton<ILocalModelSource, Speech.Speech.WorkerModelSource>();
        services.AddSingleton<Engines.Tools.ToolInstaller>();
        services.AddSingleton<Core.Tools.IToolInstaller>(s => s.GetRequiredService<Engines.Tools.ToolInstaller>());
        services.AddSingleton<Core.Tools.IToolLocator>(s => s.GetRequiredService<Engines.Tools.ToolInstaller>());
        services.AddSingleton<Core.Processes.IChildProcessGuard>(s => s.GetRequiredService<Engines.Processes.ChildProcessGuardBase>());
        services.AddSingleton<Engines.Engines.ChromeLocator>();
        services.AddSingleton<Engines.Engines.IChromeLocator>(s => s.GetRequiredService<Engines.Engines.ChromeLocator>());
        services.AddSingleton<Engines.Engines.SampleRender>();
        services.AddSingleton<Engines.Engines.ISampleRender>(s => s.GetRequiredService<Engines.Engines.SampleRender>());
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.HyperFramesEngine>();
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.RemotionEngine>();
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.RevideoEngine>();
        services.AddSingleton<Core.Engines.IThreeLibrary, Engines.Engines.ThreeLibrary>(); // 1 Dec 2026: three.js, the Three.js engine's package
        services.AddSingleton<Core.Engines.IVideoEngine, Engines.Engines.ThreeJsEngine>();
    }
}
