using TMConcept.Core.Tools;

namespace TMConcept.Desktop.Updates;

/// <summary>What <see cref="EditionInstaller"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IEditionInstaller
{
    /// <summary>The running version (whose release's Setup is installed).</summary>
    string Current { get; }

    /// <summary>This computer's runtime id.</summary>
    string Rid { get; }

    /// <summary>Whether this copy can install the installed edition: the published portable program on Windows.</summary>
    bool Available { get; }

    /// <summary>The version of the installed edition already on this computer; null when it is not installed.</summary>
    string? InstalledVersion { get; }

    /// <summary>
    /// Downloads, checks and starts Setup, then closes the app. <see cref="AppUpdateException"/> ("not_installable": this copy cannot;
    /// "already_installed": the installed edition of this version or a newer one (or of an unknown one) is on this computer, and Setup would
    /// repair or downgrade it; "no_release" / "no_asset" / "no_hash": the release, its Setup or Setup's SHA-256 is missing; "not_writable": no
    /// folder to download it into; "busy": work runs) or
    /// <see cref="ToolInstallException"/> (the download) when nothing was started.
    /// </summary>
    Task InstallAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
