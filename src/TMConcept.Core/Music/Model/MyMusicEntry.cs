namespace TMConcept.Core.Music;

/// <summary>
/// One piece of the user's own music collection (0.1.54, "Müziklerim"): its track (id <c>mine:&lt;guid&gt;</c>, the file's full path in
/// <c>&lt;data&gt;/my-music</c>) and where it came from — a file the user added, or a piece made on the "Müzik üret" page with its model,
/// prompt, reference sound and cost; music 5: a cleaned copy also names its original and its cleaner (older lists read them as empty); music
/// 3: a piece made for a video names its video and its theme, and every piece's title can be changed and its file replaced.
/// </summary>
public sealed class MyMusicEntry : IMyMusicEntry
{
    /// <summary>The track as the music choice and the video use it.</summary>
    public MusicTrack Track { get; set; } = new();

    /// <summary>Made by a music model (true) or a file the user added (false).</summary>
    public bool Generated { get; set; }

    /// <summary>The music model's catalog key ("local/ace-step-1.5"); empty for an added file.</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>The prompt as the user wrote it; empty for an added file.</summary>
    public string Prompt { get; set; } = string.Empty;

    /// <summary>The name of the reference sound the tempo came from; empty when none.</summary>
    public string ReferenceName { get; set; } = string.Empty;

    /// <summary>What it cost (USD; 0 for the local model and an added file).</summary>
    public decimal Usd { get; set; }

    /// <summary>When it was added (UTC).</summary>
    public DateTimeOffset AddedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>The id of the piece this is a cleaned copy of (music 5, "Sesi temizle"); empty for any other piece.</summary>
    public string CleanedFrom { get; set; } = string.Empty;

    /// <summary>The key of the cleaner that made this copy (music 5); empty for any other piece.</summary>
    public string Cleaner { get; set; } = string.Empty;

    /// <summary>
    /// The video the piece was made for (music 3, 3 Dec 2026: every piece a video makes is kept here); null for a piece of the "Müzik üret"
    /// page and an added file. Older lists read it as null.
    /// </summary>
    public Guid? VideoId { get; set; }

    /// <summary>The video's title when the piece was made (music 3; shown with the link, the title may change later); empty = no video.</summary>
    public string VideoTitle { get; set; } = string.Empty;

    /// <summary>What the piece is about (music 3: the words it was asked with, or the scene plan's mood and style); empty = not known.</summary>
    public string Theme { get; set; } = string.Empty;
}
