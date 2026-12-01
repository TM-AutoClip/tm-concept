using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TMConcept.Storage.Keys;

namespace TMConcept.Desktop.Os;

/// <summary>
/// Windows: DPAPI key protection, %LOCALAPPDATA% data folder, the shell's Documents folder, WaveOut sound for the player, a job object that
/// ends child processes with the app.
/// </summary>
public sealed class WindowsOsModule : IOsModule
{
    /// <inheritdoc />
    public bool IsCurrent => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public string DefaultDataDirectory() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TM Concept");

    /// <inheritdoc />
    public string DocumentsDirectory() => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    /// <inheritdoc />
    public ProcessStartInfo RevealCommand(string file) =>
        // Explorer reads "/select," and the quoted path as one argument; it opens the folder with the file selected.
        new("explorer.exe", "/select,\"" + file + "\"") { UseShellExecute = false };

    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        services.AddSingleton<IKeyProtector, DpapiKeyProtector>();
        // Who holds the files a delete could not take (named in its error, 2 Dec 2026).
        services.AddSingleton<DiskSpace.IFileHolders, DiskSpace.RestartManagerFileHolders>();
        services.AddSingleton<Core.Tools.IToolPlatform, Engines.Tools.WindowsToolPlatform>();
        services.AddSingleton<Core.Playback.IAudioOutputFactory, Playback.AudioOutputFactory<Playback.WaveOutAudioOutput>>();
        services.AddSingleton<Engines.Processes.ChildProcessGuardBase, Engines.Processes.WindowsChildProcessGuard>();
        // Graphics cards: DXGI first, the registry's 64-bit memory values for what DXGI did not give.
        services.AddSingleton<Engines.Hardware.IGraphicsAdapterSource, Engines.Hardware.DxgiAdapterSource>();
        services.AddSingleton<Engines.Hardware.IGraphicsAdapterSource, Engines.Hardware.RegistryAdapterSource>();

        // Free graphics card memory: the whole system's use (performance counter) and this process's DXGI budget; the smaller one counts.
        services.AddSingleton<Engines.Hardware.IVideoMemorySource, Engines.Hardware.PdhVideoMemorySource>();
        services.AddSingleton<Engines.Hardware.IVideoMemorySource, Engines.Hardware.DxgiAdapterSource>();
    }
}
