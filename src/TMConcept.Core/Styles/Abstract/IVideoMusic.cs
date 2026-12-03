namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoMusic"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoMusic
{
    /// <summary>Where the music comes from.</summary>
    MusicSource Source { get; }

    /// <summary>The user's own file (<see cref="MusicSource.OwnFile"/>): its full path on this computer. The template keeps only the path; every video copies the file into its version folder when it starts, so a new version of that video uses the same music.</summary>
    string File { get; }

    /// <summary>The library track (0.1.45, <see cref="MusicSource.Library"/>): a track of the ready library, or one picked from an Openverse search (its <see cref="Music.MusicTrack.File"/> is then its download on this computer). Null = each video's concept chooses a library track from its scene plan's music hints.</summary>
    Music.MusicTrack? Track { get; }

    /// <summary>The music model of generated music (0.1.46, C5; <see cref="MusicSource.Generate"/>): its catalog key "provider/id". Empty = not chosen (no default model).</summary>
    string Generator { get; }

    /// <summary>What generated music is asked to be (music 3): the "Müzik üret" page's prompt form, filled on the video page with the same component.</summary>
    Music.IMusicPromptForm Form { get; }

    /// <summary>The names on screen of the chosen model's lyric tags when the form was saved (music 3; tag key → its names).</summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>> TagNames { get; }

    /// <summary>The attribution the track asks for (optional; empty = none). Shown after the video for the description, never drawn into it.</summary>
    string Attribution { get; }

    /// <summary>The music's level where nobody speaks (dB).</summary>
    double LevelDb { get; }

    /// <summary>How much lower the music is under narration (music 3: a share of its level, 0–100 %; 50 = half).</summary>
    double DuckPercent { get; }

    /// <summary>The fade-out at the end of the video (seconds).</summary>
    double FadeOutSeconds { get; }
}
