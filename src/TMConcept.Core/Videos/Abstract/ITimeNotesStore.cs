using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The notes on a made video (<see cref="VideoFolders.NotesFile"/> in its version folder) and the scene a moment belongs to (code layout 2:
/// was the static <c>TimeNotes</c>; it reads and writes files, so it is a service from DI).
/// </summary>
public interface ITimeNotesStore
{
    /// <summary>
    /// The scene of <paramref name="input"/> playing at <paramref name="atMs"/> (1-based): the last scene that starts at or before it; before the
    /// first scene the first, past the end the last. 0 when the input has no scene.
    /// </summary>
    int SceneAt(RenderInput input, long atMs);

    /// <summary>The notes grouped by scene, in scene order, each scene's notes in time order (the "Fix" request).</summary>
    IReadOnlyList<SceneNote> ByScene(IEnumerable<TimeNote> notes);

    /// <summary>Writes the notes of a version (an empty list removes the file).</summary>
    Task WriteAsync(string versionFolder, IReadOnlyList<TimeNote> notes, CancellationToken cancellationToken);

    /// <summary>The notes of a version; empty when it has none or the file cannot be read (a warning in the log says why).</summary>
    Task<IReadOnlyList<TimeNote>> ReadAsync(string versionFolder, CancellationToken cancellationToken);
}
