namespace TMConcept.Core.Styles;

/// <summary>
/// A video's background music (0.1.44, C3; the profile's choice on the video page since 0.1.54, part of <see cref="VideoMedia"/>). The levels
/// are the defaults of <see cref="MusicMixDefaults"/>; <see cref="VideoStyleRules.MusicMix"/> keeps them inside the editor's bounds when a
/// video reads them. Review of music 3: in Concrete/ (no longer Model/) because its contract reads the prompt form and the tag names through
/// their own read-only contracts while the stored properties stay what JSON writes.
/// </summary>
public sealed class VideoMusic : IVideoMusic
{
    /// <summary>Where the music comes from.</summary>
    public MusicSource Source { get; set; } = MusicSource.Off;

    /// <summary>
    /// The user's own file (<see cref="MusicSource.OwnFile"/>): its full path on this computer. The template keeps only the path; every video
    /// copies the file into its version folder when it starts, so a new version of that video uses the same music.
    /// </summary>
    public string File { get; set; } = string.Empty;

    /// <summary>
    /// The library track (0.1.45, <see cref="MusicSource.Library"/>): a track of the ready library, or one picked from an Openverse search (its
    /// <see cref="Music.MusicTrack.File"/> is then its download on this computer). Null = each video's concept chooses a library track from its
    /// scene plan's music hints.
    /// </summary>
    public Music.MusicTrack? Track { get; set; }

    /// <summary>
    /// The music model of generated music (0.1.46, C5; <see cref="MusicSource.Generate"/>, one list of local and online models since music 3):
    /// its catalog key "provider/id" ("local/ace-step-1.5", "google/lyria-3-clip-preview", "elevenlabs/music_v1"). Empty = not chosen (no
    /// default model).
    /// </summary>
    public string Generator { get; set; } = string.Empty;

    /// <summary>
    /// What generated music is asked to be (music 3, 3 Dec 2026; TODO "video sayfası müziği" (4)): the "Müzik üret" page's prompt form (the
    /// description, the details, "Sözlü" with the words), filled on the video page with the same component. Each video's scene plan hints
    /// fill only what it leaves open (<see cref="Music.IVideoMusicBrief"/>). A new form is instrumental and empty (0.1.46's default: nothing
    /// sings over the narration). Kept for every source, so choosing generated music again finds it.
    /// </summary>
    public Music.MusicPromptForm Form { get; set; } = new();

    /// <summary>
    /// The names on screen of the chosen model's lyric tags when the form was saved (music 3; tag key → its names, <c>[koro]</c> for the
    /// chorus), so the words the video sends are read the way the page's preview read them (the pipeline has no screen texts). Empty = only
    /// the tags' own keys.
    /// </summary>
    public Dictionary<string, List<string>> TagNames { get; set; } = [];

    /// <summary>The attribution the track asks for (optional; empty = none). Shown after the video for the description, never drawn into it.</summary>
    public string Attribution { get; set; } = string.Empty;

    /// <summary>The music's level where nobody speaks (dB).</summary>
    public double LevelDb { get; set; } = MusicMixDefaults.LevelDb;

    /// <summary>How much lower the music is under narration (music 3: a share of its level, 0–100 %; 50 = half).</summary>
    public double DuckPercent { get; set; } = MusicMixDefaults.DuckPercent;

    /// <summary>The fade-out at the end of the video (seconds).</summary>
    public double FadeOutSeconds { get; set; } = MusicMixDefaults.FadeOutSeconds;

    /// <inheritdoc />
    /// <remarks>Review of music 3: the contract reads the form through its own contract (the stored form stays the record JSON writes).</remarks>
    Music.IMusicPromptForm IVideoMusic.Form => Form;

    /// <inheritdoc />
    /// <remarks>Review of music 3: read only, as lists the reader cannot change (the stored names stay what JSON writes).</remarks>
    IReadOnlyDictionary<string, IReadOnlyList<string>> IVideoMusic.TagNames =>
        (TagNames ?? []).ToDictionary(n => n.Key, n => (IReadOnlyList<string>)n.Value, StringComparer.Ordinal);
}
