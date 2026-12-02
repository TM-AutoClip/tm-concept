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

    /// <summary>The music model of generated music (0.1.46, C5; <see cref="MusicSource.GenerateLocal"/> / <see cref="MusicSource.GenerateOnline"/>): its catalog key "provider/id" ("local/ace-step-1.5", "google/lyria-3-clip-preview", "elevenlabs/music_v1"). Empty = not chosen.</summary>
    string Generator { get; }

    /// <summary>Generated music without words (0.1.46; the default: nothing sings over the narration).</summary>
    bool Instrumental { get; }

    /// <summary>The attribution the track asks for (optional; empty = none). Shown after the video for the description, never drawn into it.</summary>
    string Attribution { get; }

    /// <summary>The music's level where nobody speaks (dB).</summary>
    double LevelDb { get; }

    /// <summary>How much lower the music is under narration (dB, 0 or below).</summary>
    double DuckDb { get; }

    /// <summary>The fade-out at the end of the video (seconds).</summary>
    double FadeOutSeconds { get; }
}
