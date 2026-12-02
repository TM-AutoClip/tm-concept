using TMConcept.Core.Tools;

namespace TMConcept.Desktop.Updates;

/// <summary>What <see cref="AppUpdater"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IAppUpdater
{
    /// <summary>The running version.</summary>
    string Current { get; }

    /// <summary>This computer's runtime id (which release file fits).</summary>
    string Rid { get; }

    /// <summary>
    /// The newer release as an offer, or null when the running version is the newest (or nothing is known). GitHub is asked every time (a
    /// conditional request).
    /// </summary>
    Task<UpdateOffer?> CheckAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The start's look: nothing when it is turned off; otherwise the newer release, offered once a day at most (the same version is not
    /// shown again within a day after "Later").
    /// </summary>
    Task<UpdateOffer?> CheckAtStartAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Installs a confirmed offer: downloads its file (progress, retries, resume), checks the SHA-256, unpacks it, stops the idle speech
    /// worker, replaces the program and starts it again (this app closes). <see cref="AppUpdateException"/> or
    /// <see cref="ToolInstallException"/> when nothing was replaced.
    /// </summary>
    Task InstallAsync(UpdateOffer offer, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
