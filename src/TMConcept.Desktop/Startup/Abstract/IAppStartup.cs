using Avalonia.Controls.ApplicationLifetimes;

namespace TMConcept.Desktop.Startup;

/// <summary>What <see cref="AppStartup"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IAppStartup
{
    /// <summary>Runs the flow; <paramref name="splash"/> is the splash window the start shows until the next window opens.</summary>
    void Run(IClassicDesktopStyleApplicationLifetime desktop, StartupSplash splash);

    /// <summary>
    /// Shows and activates the main window (second start); before it opens, the splash, first-run or unlock window is brought to the front.
    /// </summary>
    void ShowMainWindow();

    /// <summary>Ends the app.</summary>
    void Quit();
}
