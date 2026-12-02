using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Components;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Components;

/// <summary>
/// The components after a new app version, or on request (General settings). What "was installed" comes from the install record
/// (<see cref="IInstallRecord"/>, kept outside the components folder, with the app version of each install) and from the folders that hold
/// an install; an empty folder or a partial download does not count.
/// <list type="bullet">
/// <item><see cref="UpdateAsync"/> installs again, through the one install flow (<see cref="ComponentInstallFlow"/>: one confirmation, the
/// install window), what was installed before and is now missing or changed; each of them loses its old files for good right before its
/// download (<see cref="ComponentPlanner"/>), nothing else is touched.</item>
/// <item><see cref="ReinstallAsync"/> (28 Nov 2026, the developer: "sıfırdan kur ve güncellerde modelleri silecek önce, kalıcı tekte silecek,
/// geri dönüşüm değil, sonra indirecek"): ends the idle speech workers and the app's own Ollama, writes what was installed into the install
/// journal (<see cref="IInstallJournal"/>), deletes the whole components folder (<c>&lt;data&gt;/tools</c>) for good (no recycle bin, no
/// folder set aside, no second copy: until 0.1.56 the old folder was renamed aside while the new one was installed and the disk held both),
/// and only then installs what was there. A declined, cancelled, failed or cut-short install leaves the rest in the journal: the next start
/// deletes the half-finished one's files and downloads what is missing again; the finished components stay.</item>
/// </list>
/// The database, the key file, the profiles, the concepts and the videos are outside that folder and never touched.
/// </summary>
public sealed class ComponentReinstaller(IComponentPlanner planner, IComponentInstallFlow flow, Core.DiskSpace.IFolderDiscard discard, AppPaths paths,
    Speech.Speech.SpeechWorkerClient speech, Speech.Python.PythonWorkerClient python, IActivityLog activity, IAppText text, IComponentWorkGate gate,
    IInstallJournal journal, ILogger<ComponentReinstaller> logger, Core.AppOllama.IAppOllamaServer ollama, Dialogs.IInstallDialog window) : IComponentReinstaller
{
    /// <summary>The code of the delete line in the reinstall window.</summary>
    public const string DeleteStep = "tools-delete";

    /// <summary>The text of what an install confirmation says a cancel means here.</summary>
    public const string PurposeKey = "install.purpose.update";

    /// <summary>
    /// Where the components live, as the user knows the folder: <c>%LOCALAPPDATA%\TM Concept\tools</c> on Windows,
    /// <c>~/.local/share/tm-concept/tools</c> on Linux (a portable data folder as it is).
    /// </summary>
    public string Location() => Location(paths.ToolsDirectory);

    /// <summary>The components folder (its size goes into the reinstall confirmation).</summary>
    public string Folder => paths.ToolsDirectory;

    /// <summary>A folder as the user knows it (<see cref="Location()"/>).</summary>
    private static string Location(string tools)
    {
        ArgumentNullException.ThrowIfNull(tools);
        if (OperatingSystem.IsWindows())
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (local.Length > 0 && tools.StartsWith(local + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                return "%LOCALAPPDATA%" + tools[local.Length..];
            }
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return home.Length > 0 && tools.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? "~" + tools[home.Length..] : tools;
    }

    /// <summary>
    /// The codes of the components that were installed (this version's or an earlier one's): the install record's and those on disk, after
    /// looking at the disk again.
    /// </summary>
    public Task<IReadOnlyList<string>> InstalledAsync(CancellationToken cancellationToken) => planner.InstalledAsync(cancellationToken);

    /// <summary>
    /// Whether every one of <paramref name="codes"/> was installed by app version <paramref name="version"/> (the install record): then
    /// there is nothing to update for it. 2 Dec 2026: a reinstall that the next start finished (the install journal) recorded each component
    /// with the new version, but not the version itself, so the question came back and "Reinstall" downloaded everything again, start after
    /// start.
    /// </summary>
    public bool AllInstalledWith(IReadOnlyCollection<string> codes, string version)
    {
        ArgumentNullException.ThrowIfNull(codes);
        ArgumentException.ThrowIfNullOrEmpty(version);
        var records = planner.Recorded();
        return codes.Count > 0 && codes.All(c => records.Any(r => r.Code == c && string.Equals(r.AppVersion, version, StringComparison.Ordinal)));
    }

    /// <summary>Installs again what was installed before and is now missing or changed (one confirmation lists the downloads).</summary>
    public async Task<InstallOutcome> UpdateAsync(CancellationToken cancellationToken)
    {
        var codes = await InstalledAsync(cancellationToken).ConfigureAwait(true);
        logger.LogInformation("Components update: {Count} were installed before ({Codes})", codes.Count, string.Join(", ", codes));
        return codes.Count == 0 ? new InstallOutcome(true, string.Empty) : await flow.EnsureAsync(codes, PurposeKey, null, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// Deletes the whole components folder for good, then installs again what was installed (one confirmation lists the downloads). What is
    /// not installed in the end stays in the install journal and is downloaded again from the next start.
    /// </summary>
    public async Task<InstallOutcome> ReinstallAsync(CancellationToken cancellationToken)
    {
        var codes = await InstalledAsync(cancellationToken).ConfigureAwait(true);
        var tools = paths.ToolsDirectory;
        logger.LogInformation("Components reinstall: {Count} were installed ({Codes})", codes.Count, string.Join(", ", codes));
        if (!await Task.Run(() => speech.StopIfIdle() & python.StopIfIdle(), CancellationToken.None).ConfigureAwait(true))
        {
            logger.LogInformation("Components reinstall: the speech worker is speaking; nothing was changed");
            return new InstallOutcome(false, text["components.reinstall.busy"]);
        }

        // 0.1.27: a library this process loaded from the folder (PDFium, the OCR's DirectML runtime) stays loaded until the app ends, so its
        // files cannot be deleted: the user is told to restart first (nothing is deleted, so nothing is half gone).
        if (planner.All.Where(c => c.LoadedInProcess).Select(c => c.Name).ToList() is { Count: > 0 } loaded)
        {
            logger.LogInformation("Components reinstall: {Components} loaded by this process; nothing was changed", string.Join(", ", loaded));
            var reason = text.Format("components.loaded_restart", string.Join(", ", loaded));
            activity.Add(ActivityLevel.Warning, reason);
            return new InstallOutcome(false, reason);
        }

        // While this runs the start-up sweep and the storage page leave the components folder alone.
        using var hold = gate.Install();

        // Written before the delete: from here on a close in the middle (a crash, a power cut) is finished at the next start.
        journal.Begin(codes);
        if (Directory.Exists(tools))
        {
            var size = await Task.Run(() => Core.DiskSpace.DiskSizes.Of(tools), CancellationToken.None).ConfigureAwait(true);
            logger.LogInformation("Components reinstall: the components folder holds {Bytes} bytes before the delete", size);
            var failure = await DeleteAsync(tools, size, cancellationToken).ConfigureAwait(true);
            if (failure.Length > 0)
            {
                // What was deleted stays deleted; the journal keeps every component, so the next start deletes what is left of them and offers
                // their download (one confirmation, the install window). Once they are installed by this version, the version question does
                // not come back (IVersionCheck): no loop.
                return new InstallOutcome(false, failure);
            }

            var left = await Task.Run(() => Core.DiskSpace.DiskSizes.Of(tools), CancellationToken.None).ConfigureAwait(true);
            logger.LogInformation("Components reinstall: the components folder ({Bytes} bytes) was deleted permanently ({Left} bytes left); installing {Count} component(s)",
                size, left, codes.Count);
            activity.Add(ActivityLevel.Info, text.Format("components.reinstall.deleted", Localization.ByteSizeText.Of(size, text.Culture)));
        }

        InstallOutcome outcome;
        try
        {
            await planner.RefreshAllAsync(cancellationToken).ConfigureAwait(true);
            outcome = codes.Count == 0 ? new InstallOutcome(true, string.Empty) : await flow.EnsureAsync(codes, PurposeKey, null, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            logger.LogError(ex, "Components reinstall: the install stopped");
            outcome = new InstallOutcome(false, text.Format("install.failed", ex.Message));
        }

        var after = await Task.Run(() => Core.DiskSpace.DiskSizes.Of(tools), CancellationToken.None).ConfigureAwait(true);
        logger.LogInformation("Components reinstall: the components folder holds {Bytes} bytes after the install", after);
        if (outcome.Ready)
        {
            activity.Add(ActivityLevel.Info, text["components.reinstall.done"]);
            return outcome;
        }

        logger.LogInformation("Components reinstall did not finish ({Reason}); what is missing is downloaded again from the next start", outcome.Reason);
        return outcome with { Reason = Join(outcome.Reason, text["components.reinstall.resume"]) };
    }

    /// <summary>
    /// Deletes the components folder for good inside the install window (2 Dec 2026: the delete of tens of GB ran with nothing on screen, the
    /// developer closed the app meanwhile): one line with the bytes deleted so far, Cancel stops between two files. Returns the reason shown
    /// when it did not finish (empty = deleted); the window keeps a failure on screen until it is closed.
    /// </summary>
    private async Task<string> DeleteAsync(string tools, long size, CancellationToken cancellationToken)
    {
        var total = Localization.ByteSizeText.Of(size, text.Culture);
        using var model = new Dialogs.InstallViewModel(text["components.reinstall.window"], [(DeleteStep, text.Format("components.reinstall.deleting", total))], text);
        return await window.RunAsync(model, async m =>
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, m.Cancellation);
            var progress = new Progress<long>(bytes =>
            {
                var share = size > 0 ? Math.Clamp((double)bytes / size, 0, 1) : 1;
                m.Percent = Math.Round(share * 100);
                m.Apply(new ComponentStep(0, DeleteStep, ComponentStepState.Running, share,
                    text.Format("components.reinstall.deleted_so_far", Localization.ByteSizeText.Of(bytes, text.Culture), total)));
            });
            m.Apply(new ComponentStep(0, DeleteStep, ComponentStepState.Running, 0, string.Empty));
            try
            {
                await StopOllamaAsync().ConfigureAwait(true);
                await discard.DiscardAsync(tools, progress, linked.Token).ConfigureAwait(true);
                m.Apply(new ComponentStep(0, DeleteStep, ComponentStepState.Done, 1, string.Empty));
                return string.Empty;
            }
            catch (OperationCanceledException) when (linked.Token.IsCancellationRequested)
            {
                logger.LogInformation("Components reinstall: the delete of the components folder was cancelled; the rest goes at the next start");
                var line = text.Format("components.reinstall.delete_cancelled", Location());
                activity.Add(ActivityLevel.Warning, line);
                m.Apply(new ComponentStep(0, DeleteStep, ComponentStepState.Failed, 0, line));
                return line;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                // A file held by a program (named in the message when Windows knows it), no rights: what was deleted stays deleted.
                logger.LogError(LogEvents.OnScreen, ex, "Components reinstall: the components folder could not be deleted completely");
                var line = text.Format("components.reinstall.delete_failed", ex.Message, Location());
                activity.Add(ActivityLevel.Error, line);
                m.Apply(new ComponentStep(0, DeleteStep, ComponentStepState.Failed, 0, line));
                return line;
            }
        }).ConfigureAwait(true);
    }

    /// <summary>Ends the app's own Ollama (it runs from the components folder; a running server keeps its files from being deleted).</summary>
    private async Task StopOllamaAsync()
    {
        if (!ollama.Running)
        {
            return;
        }

        try
        {
            await ollama.StopAsync(CancellationToken.None).ConfigureAwait(true);
            logger.LogInformation("Components reinstall: the app's Ollama was stopped before the components folder is deleted");
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            logger.LogWarning(ex, "Components reinstall: the app's Ollama could not be stopped");
        }
    }

    private static string Join(string first, string second) => first.Length == 0 ? second : first + " " + second;
}
