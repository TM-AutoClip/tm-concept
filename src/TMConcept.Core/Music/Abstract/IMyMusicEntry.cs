namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MyMusicEntry"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMyMusicEntry
{
    /// <summary>The track as the music choice and the video use it.</summary>
    MusicTrack Track { get; }

    /// <summary>Made by a music model (true) or a file the user added (false).</summary>
    bool Generated { get; }

    /// <summary>The music model's catalog key ("local/ace-step-1.5"); empty for an added file.</summary>
    string Model { get; }

    /// <summary>The prompt as the user wrote it; empty for an added file.</summary>
    string Prompt { get; }

    /// <summary>The name of the reference sound the tempo came from; empty when none.</summary>
    string ReferenceName { get; }

    /// <summary>What it cost (USD; 0 for the local model and an added file).</summary>
    decimal Usd { get; }

    /// <summary>When it was added (UTC).</summary>
    DateTimeOffset AddedAtUtc { get; }

    /// <summary>The id of the piece this is a cleaned copy of (music 5, "Sesi temizle"); empty for any other piece.</summary>
    string CleanedFrom { get; }

    /// <summary>The key of the cleaner that made this copy (music 5); empty for any other piece.</summary>
    string Cleaner { get; }

    /// <summary>The video the piece was made for (music 3); null for a piece of the "Müzik üret" page and an added file.</summary>
    Guid? VideoId { get; }

    /// <summary>The video's title when the piece was made (music 3); empty = no video.</summary>
    string VideoTitle { get; }

    /// <summary>What the piece is about (music 3); empty = not known.</summary>
    string Theme { get; }
}
