namespace TMConcept.Desktop.Components;

/// <summary>The install of the ready music library (S3, B8): one confirmation through the app's install flow; nothing is downloaded before the yes.</summary>
public interface IMusicLibraryInstaller
{
    /// <summary>Installs the library after the user agreed; true when it is ready afterwards (a reason for not installing goes to the log and the activity panel).</summary>
    Task<bool> InstallAsync();
}
