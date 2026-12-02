namespace TMConcept.Engines.Playback;

/// <summary>One play of the ffmpeg playback: its processes and its last error lines.</summary>
internal interface IPlaybackSession
{
    /// <summary>Which play this is.</summary>
    int Generation { get; }

    /// <summary>Keeps an error line of ffmpeg.</summary>
    void Error(string? line);

    /// <summary>The last error lines.</summary>
    string LastError();

    /// <summary>Ends every process of the play.</summary>
    void Kill();
}
