using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Components;

/// <summary>
/// The list of installed components on Settings → General (big classes 2: a part of <see cref="GeneralSettingsViewModel"/>): what is on disk
/// with its size, an incomplete one marked, and on Linux the apt command for Chrome's missing libraries.
/// </summary>
public interface IInstalledComponentList
{
    /// <summary>
    /// The rows of the components on disk (or ready from the system) and the apt command for the libraries an engine's Chrome misses (empty
    /// when none is missing or no engine is installed).
    /// </summary>
    Task<(IReadOnlyList<ComponentRowViewModel> Rows, string MissingLibraries)> ReadAsync();
}
