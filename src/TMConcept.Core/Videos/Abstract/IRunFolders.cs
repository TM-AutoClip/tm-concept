using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>
/// The folders of a video run (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>): removing what a
/// failed run wrote, copying an engine project and keeping a version's sources.
/// </summary>
public interface IRunFolders
{
    /// <summary>Removes a folder; a file still held (a process that was just killed) is logged and left for the start-up clean-up.</summary>
    void TryDelete(string folder);

    /// <summary>Removes a file; a file still held is logged and left.</summary>
    void TryDeleteFile(string file);

    /// <summary>Copies a folder with its sub folders (the engine's temporary files and packages are left out).</summary>
    void CopyProject(string from, string to);

    /// <summary>
    /// After a failure or a cancel: the library keeps nothing of this run and the work folder is emptied except a rejected code, which stays
    /// for reading until the start-up clean-up.
    /// </summary>
    void CleanFailed(string work, VersionTarget target);

    /// <summary>
    /// Keeps what a later version needs to render the same code again without a model call: the engine project as it rendered and the scene
    /// clips (WAV, as the voice made them).
    /// </summary>
    void KeepSources(string project, string version, IReadOnlyList<SpeechClip?> clips);
}
