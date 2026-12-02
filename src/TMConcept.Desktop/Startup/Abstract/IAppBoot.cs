using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Desktop.Startup;

/// <summary>What <see cref="AppBoot"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IAppBoot
{
    /// <summary>The services, once the first start step has built them (the program disposes them at exit).</summary>
    ServiceProvider? Services { get; }

    /// <summary>Shows the splash window and runs the start (on the interface thread, from the application's initialization).</summary>
    void Start(IClassicDesktopStyleApplicationLifetime desktop);

    /// <summary>A second start asked for the window: the splash while the start runs, else the main (or first-run / unlock) window.</summary>
    void ShowRequested();
}
