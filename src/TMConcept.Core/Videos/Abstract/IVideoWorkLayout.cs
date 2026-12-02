namespace TMConcept.Core.Videos;

/// <summary>
/// Where a video's work happens (code layout 2, report "concept-kod-duzeni-taramasi" B23: the work folder names were text in many files, now
/// one place): the run folders and the scene images under the app's work folder, the folders the start-up clean-up empties, and the parts of
/// one run's folder (the engine project, the plan previews, the quality round files, the silent render). The kept version folder's own
/// names stay in <see cref="VideoFolders"/> (they are a file format on disk).
/// </summary>
public interface IVideoWorkLayout
{
    /// <summary>The folder of every video run (<c>work/videos</c>).</summary>
    string RunsRoot { get; }

    /// <summary>The work folder of one run (<c>work/videos/&lt;id&gt;</c>).</summary>
    string RunFolder(Guid id);

    /// <summary>The folder of every concept's paid scene images (<c>work/scene-images</c>).</summary>
    string SceneImagesRoot { get; }

    /// <summary>The paid scene images of one concept, kept for a retry (<c>work/scene-images/&lt;concept&gt;</c>).</summary>
    string SceneImageFolder(Guid conceptId);

    /// <summary>The files played to listen to a voice (emptied at start).</summary>
    string ListenFolder { get; }

    /// <summary>The engines' sample renders (emptied at start).</summary>
    string SampleFolder { get; }

    /// <summary>The cached narration (kept for <see cref="VideoPipeline.WorkKeep"/>).</summary>
    string SpeechCacheFolder { get; }

    /// <summary>The voice sample work files (kept a day).</summary>
    string VoicesFolder { get; }

    /// <summary>The engine project inside a run's folder.</summary>
    string Project(string work);

    /// <summary>The engine project's folder of files the page loads by address (fonts under it), inside a project.</summary>
    string PublicFolder(string project);

    /// <summary>The folder of one plan preview (<paramref name="name"/>) inside a run's folder.</summary>
    string Preview(string work, string name);

    /// <summary>The quality review's files inside a run's folder.</summary>
    string Quality(string work);

    /// <summary>The engine's render without sound inside a run's folder.</summary>
    string SilentVideo(string work);

    /// <summary>The video while the sound is put in (renamed when it is complete).</summary>
    string PartialVideo(string work);
}
