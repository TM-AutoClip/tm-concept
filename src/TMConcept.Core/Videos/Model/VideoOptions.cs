using TMConcept.Core.Engines;
using TMConcept.Core.Images;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>The settings a video is made with (stored with the queue item and the video).</summary>
public sealed class VideoOptions : IVideoOptions
{
    /// <summary>Engine.</summary>
    public EngineKind Engine { get; set; } = EngineKind.HyperFrames;

    /// <summary>
    /// How the code model wrote the code (1 Dec 2026, Three.js: free code or the app's templates; set when the code is asked for,
    /// <see cref="IVideoEngine.CodeMode"/>). Kept with the version, so a version made again from its kept code still says how it was made.
    /// </summary>
    public EngineCodeMode CodeMode { get; set; }

    /// <summary>Code model provider.</summary>
    public string CodeProvider { get; set; } = string.Empty;

    /// <summary>Code model id.</summary>
    public string CodeModel { get; set; } = string.Empty;

    /// <summary>Where scene images come from.</summary>
    public string Images { get; set; } = ImageSources.None;

    /// <summary>Narration on.</summary>
    public bool Speech { get; set; } = true;

    /// <summary>
    /// Subtitles burned into the picture. Since templates it follows <see cref="Settings"/> (set together when a video starts); read it
    /// through <see cref="Styles.IStyleResolver.SubtitlesOn"/>.
    /// </summary>
    public bool Subtitles { get; set; } = true;

    /// <summary>
    /// The settings the video was made with (S1, 28 Nov 2026; <see cref="Styles.IVideoSettingsProvider"/>): the template copy and the
    /// profile's look, music and reference as they were when the video started, frozen (a later edit or delete does not change them; a new
    /// version from kept code keeps them). <c>null</c> for videos made before templates, or before 0.1.63 (the settings were stored in
    /// another shape then and are not read): they behave as before (<see cref="Subtitles"/>, no progress bar, the default look).
    /// </summary>
    public VideoSettings? Settings { get; set; }
}
