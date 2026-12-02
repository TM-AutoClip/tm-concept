using TMConcept.Core.Components;
using TMConcept.Core.Tools;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Components;

/// <inheritdoc cref="IInstalledComponentList" />
public sealed class InstalledComponentList(IComponentPlanner components, IToolPlatform platform, IAppText text) : InstalledComponentListBase
{
    /// <inheritdoc />
    protected override async Task<IReadOnlyList<ComponentRowViewModel>> RowsAsync()
    {
        // A Node.js on the PATH makes the engines ready only after it was looked at (once per run).
        await components.RefreshAllAsync(CancellationToken.None).ConfigureAwait(true);

        // Listed by what is on disk, not only what is ready: weights whose program was removed, packages without Node.js or ffmpeg and a
        // half-finished download still take space and must be removable ("incomplete"). The system's copy of a program shows when ready.
        return await Task.Run(() => components.All.Select(c =>
        {
            var ready = c.Ready;
            if (c.Folders().Count == 0)
            {
                return ready ? new ComponentRowViewModel(c, text["components.system"], false, false) : null;
            }

            var size = components.Size(c);
            return ready || size > 0
                ? new ComponentRowViewModel(c, ComponentInstallFlow.Megabytes(size) + " MB", ready && c is Engines.Components.EngineComponent, !ready)
                : null;
        }).OfType<ComponentRowViewModel>().ToList()).ConfigureAwait(true);
    }

    /// <inheritdoc />
    protected override Task<IReadOnlyList<string>> MissingLibrariesAsync() => platform.MissingLibrariesAsync(CancellationToken.None);
}
