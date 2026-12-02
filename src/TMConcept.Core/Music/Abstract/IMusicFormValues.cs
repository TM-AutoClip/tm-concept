namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicFormValues"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicFormValues
{
    /// <summary>The own file's full path (kept for every source, so choosing the own file again finds it).</summary>
    string File { get; }

    /// <summary>The attribution the track asks for.</summary>
    string Attribution { get; }

    /// <summary>Generated music without words.</summary>
    bool Instrumental { get; }

    /// <summary>The music's level where nobody speaks (dB).</summary>
    double LevelDb { get; }

    /// <summary>How much lower the music is under narration (dB).</summary>
    double DuckDb { get; }

    /// <summary>The fade-out at the end of the video.</summary>
    double FadeOutSeconds { get; }

    /// <summary>The library or Openverse track picked (null = the concept chooses).</summary>
    MusicTrack? LibraryTrack { get; }

    /// <summary>The piece of "Müziklerim" chosen.</summary>
    MusicTrack? MyTrack { get; }

    /// <summary>The local music model's key ("provider/id").</summary>
    string LocalModel { get; }

    /// <summary>The online music model's key.</summary>
    string OnlineModel { get; }
}
