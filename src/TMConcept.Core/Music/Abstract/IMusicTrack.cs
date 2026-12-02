namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicTrack"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicTrack
{
    /// <summary>Its id: <c>incompetech:&lt;name&gt;</c> or <c>openverse:&lt;id&gt;</c>.</summary>
    string Id { get; }

    /// <summary>Its title.</summary>
    string Title { get; }

    /// <summary>Who made it.</summary>
    string Artist { get; }

    /// <summary>Its page at the source (where its licence is stated).</summary>
    string PageUrl { get; }

    /// <summary>The address of the file.</summary>
    string DownloadUrl { get; }

    /// <summary>Its licence as people read it ("CC BY 4.0", "CC0 1.0").</summary>
    string License { get; }

    /// <summary>The credit it asks for (empty for CC0).</summary>
    string Attribution { get; }

    /// <summary>Its moods (<see cref="MusicTags.Moods"/>).</summary>
    List<string> Moods { get; }

    /// <summary>Its styles (<see cref="MusicTags.Styles"/>).</summary>
    List<string> Styles { get; }

    /// <summary>Its tempo in beats per minute as the source states it (0 = not known).</summary>
    int Bpm { get; }

    /// <summary>Its length in seconds as the source states it (0 = not known).</summary>
    int DurationSeconds { get; }

    /// <summary>The file's size in bytes (0 = not known).</summary>
    long Bytes { get; }

    /// <summary>The file's SHA-256 (the library's tracks only; empty for an Openverse track).</summary>
    string Sha256 { get; }

    /// <summary>The file: for a library track its name in the library folder; for a picked Openverse track the full path of its download on this computer.</summary>
    string File { get; }
}
