using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Components;

/// <summary>What <see cref="ComponentReinstaller"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IComponentReinstaller
{
    /// <summary>
    /// Where the components live, as the user knows the folder: <c>%LOCALAPPDATA%\TM Concept\tools</c> on Windows,
    /// <c>~/.local/share/tm-concept/tools</c> on Linux (a portable data folder as it is).
    /// </summary>
    string Location();

    /// <summary>The components folder (its size goes into the reinstall confirmation).</summary>
    string Folder { get; }

    /// <summary>
    /// The codes of the components that were installed (this version's or an earlier one's): the install record's and those on disk, after
    /// looking at the disk again.
    /// </summary>
    Task<IReadOnlyList<string>> InstalledAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Whether every one of <paramref name="codes"/> was installed by app version <paramref name="version"/> (the install record): then
    /// there is nothing to update for it. 2 Dec 2026: a reinstall that the next start finished (the install journal) recorded each component
    /// with the new version, but not the version itself, so the question came back and "Reinstall" downloaded everything again, start after
    /// start.
    /// </summary>
    bool AllInstalledWith(IReadOnlyCollection<string> codes, string version);

    /// <summary>Installs again what was installed before and is now missing or changed (one confirmation lists the downloads).</summary>
    Task<InstallOutcome> UpdateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the whole components folder for good, then installs again what was installed (one confirmation lists the downloads). What is
    /// not installed in the end stays in the install journal and is downloaded again from the next start.
    /// </summary>
    Task<InstallOutcome> ReinstallAsync(CancellationToken cancellationToken);
}
