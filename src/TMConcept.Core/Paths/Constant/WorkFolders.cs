namespace TMConcept.Core.Paths;

/// <summary>
/// Folders under <see cref="IAppPaths.WorkDirectory"/> that more than one place names (the writer, the start-up clean-up
/// (<see cref="Videos.VideoPipeline.CleanWork"/>) and the storage page's row).
/// </summary>
public static class WorkFolders
{
    /// <summary>
    /// whisper.cpp's work folders (<c>whisper/&lt;guid&gt;</c>, the narration as 16 kHz WAV). A folder that could not be deleted at the end of
    /// a hearing used to stay for good (plan "gelistirici-todo-concept-plani" L2); since 1 Dec 2026 the start-up clean-up empties it.
    /// </summary>
    public const string Whisper = "whisper";

    /// <summary>
    /// The temporary folder of the Python child processes (voices, local music): their TEMP / TMP / TMPDIR point here, so a killed process
    /// leaves its temporary files under the app's work folder instead of the user's %TEMP% (plan L5, 1 Dec 2026); emptied at start.
    /// </summary>
    public const string ChildTemp = "py-tmp";
}
