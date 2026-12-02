using TMConcept.Core.Engines;
using TMConcept.Core.Images;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoOptions"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoOptions
{
    /// <summary>Engine.</summary>
    EngineKind Engine { get; }

    /// <summary>How the code model wrote the code (1 Dec 2026, Three.js: free code or the app's templates; set when the code is asked for, <see cref="IVideoEngine.CodeMode"/>). Kept with the version, so a version made again from its kept code still says how it was made.</summary>
    EngineCodeMode CodeMode { get; }

    /// <summary>Code model provider.</summary>
    string CodeProvider { get; }

    /// <summary>Code model id.</summary>
    string CodeModel { get; }

    /// <summary>Where scene images come from.</summary>
    string Images { get; }

    /// <summary>Narration on.</summary>
    bool Speech { get; }

    /// <summary>Subtitles burned into the picture. Since templates it follows <see cref="Settings"/> (set together when a video starts); read it through <see cref="Styles.IStyleResolver.SubtitlesOn"/>.</summary>
    bool Subtitles { get; }

    /// <summary>The settings the video was made with (S1, 28 Nov 2026; <see cref="Styles.IVideoSettingsProvider"/>): the template copy and the profile's look, music and reference as they were when the video started, frozen (a later edit or delete does not change them; a new version from kept code keeps them). <c>null</c> for videos made before templates, or before 0.1.63 (the settings were stored in another shape then and are not read): they behave as before (<see cref="Subtitles"/>, no progress bar, the default look).</summary>
    VideoSettings? Settings { get; }
}
