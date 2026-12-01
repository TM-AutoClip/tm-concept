namespace TMConcept.Core.Components;

/// <summary>
/// What an install run leaves behind that no component needs (2 Dec 2026, the developer: "eski kopya/önbellek kalmasın"): run once after
/// every install run of the one install flow, whatever its outcome, so a cache never grows from run to run. Every carrier of this interface
/// is run (the list comes from DI). A failure only writes a warning.
/// </summary>
public interface IInstallCleanup
{
    /// <summary>Deletes what the install run left; true when something was cleaned.</summary>
    Task<bool> CleanAsync(CancellationToken cancellationToken);
}
