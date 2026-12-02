using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Components;

/// <summary>
/// The installed list (<see cref="IInstalledComponentList"/>): the rows first, then the missing libraries only when an engine is there
/// (Chrome's libraries matter only for an engine); a subclass reads the rows and asks the platform.
/// </summary>
public abstract class InstalledComponentListBase : IInstalledComponentList
{
    /// <inheritdoc />
    public async Task<(IReadOnlyList<ComponentRowViewModel> Rows, string MissingLibraries)> ReadAsync()
    {
        var rows = await RowsAsync().ConfigureAwait(true);
        IReadOnlyList<string> missing = rows.Any(r => r.Component is Engines.Components.EngineComponent && !r.Incomplete)
            ? await MissingLibrariesAsync().ConfigureAwait(true)
            : [];
        return (rows, missing.Count == 0 ? string.Empty : "sudo apt install " + string.Join(' ', missing));
    }

    /// <summary>The rows of what is on disk or ready.</summary>
    protected abstract Task<IReadOnlyList<ComponentRowViewModel>> RowsAsync();

    /// <summary>The system libraries an engine's Chrome misses (Linux; none elsewhere).</summary>
    protected abstract Task<IReadOnlyList<string>> MissingLibrariesAsync();
}
