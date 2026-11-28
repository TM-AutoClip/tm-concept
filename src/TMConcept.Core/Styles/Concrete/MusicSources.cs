namespace TMConcept.Core.Styles;

/// <summary>
/// The audio file kinds of the music sources (0.1.44). The sources themselves are DI services since S2 (28 Nov 2026,
/// <see cref="Music.IMusicSourceCatalog"/>, in the form's order).
/// </summary>
public static class MusicSources
{
    /// <summary>The audio file kinds the user can choose as own music (ffmpeg reads them all).</summary>
    public static IReadOnlyList<string> FilePatterns { get; } = ["*.mp3", "*.wav", "*.ogg", "*.opus", "*.m4a", "*.aac", "*.flac"];
}
