namespace TMConcept.Desktop.Updates;

/// <summary>What <see cref="SelfReplacer"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface ISelfReplacer
{
    /// <summary>The running program file.</summary>
    string ProgramPath { get; }

    /// <summary>
    /// Whether this is the published single-file program: not run by the dotnet host, and no separate TMConcept.dll next to it (a build from
    /// source has one; the published program carries everything inside).
    /// </summary>
    bool IsPackaged { get; }

    /// <summary>The folder where a new version is downloaded and unpacked (next to the program: the same drive, so the swap is a rename).</summary>
    string Staging { get; }

    /// <summary>Whether the program's folder can be written (Program Files or a read-only mount cannot).</summary>
    bool CanWrite();

    /// <summary>
    /// The new program file from a downloaded release file: the file itself (Windows), or the program unpacked from the archive (Linux).
    /// Throws <see cref="InvalidDataException"/> for an archive without the program or with a path that leaves its folder.
    /// </summary>
    string Unpack(string downloaded);

    /// <summary>
    /// Puts <paramref name="newProgram"/> in the place of the running program (see the class) and returns its path (the running one's,
    /// <see cref="ProgramPath"/>). The files next to an unpacked program are copied next to the running one first. On failure the running
    /// program keeps its name and the exception goes up.
    /// </summary>
    string Replace(string newProgram);

    /// <summary>
    /// The previous version's program file an update left (Windows: <c>&lt;name&gt;.old</c>); null when there is none. It is kept until the new
    /// version has opened the database and shown its main window, so a failed database upgrade can still go back to it.
    /// </summary>
    string? PreviousProgram { get; }

    /// <summary>
    /// After the main window opened (the database is unlocked and upgraded): removes what an update left (the old program file on Windows, the
    /// download folder). Failures are only logged.
    /// </summary>
    void CleanUp();
}
