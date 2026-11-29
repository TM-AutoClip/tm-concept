namespace TMConcept.Engines.Playback;

/// <summary>
/// The in-app player's engine (S3, 28 Nov 2026, from the code layout report: the player and the coming music preview took the ffmpeg class
/// itself and could not be given another one in a test): open a video, play from a position, pause, seek a single picture, the volume and
/// the newest frame to copy. Events come from background threads.
/// </summary>
public interface IMediaPlayback : IDisposable
{
    /// <summary>A new frame is ready (<see cref="CopyLatest"/>); background thread.</summary>
    event Action? FrameReady;

    /// <summary>Playing stopped by itself (end or error); background thread. Not raised for <see cref="Pause"/> or <see cref="Stop"/>.</summary>
    event Action<PlaybackStop>? Stopped;

    /// <summary>Whether it plays.</summary>
    bool IsPlaying { get; }

    /// <summary>Whether the last play has sound on a device (false: no device, or the video has no sound).</summary>
    bool HasSound { get; }

    /// <summary>Current position (ms).</summary>
    long PositionMs { get; }

    /// <summary>Volume 0–1.</summary>
    double Volume { get; set; }

    /// <summary>Whether a frame is waiting to be copied (false after <see cref="ReleaseFrame"/> until a new one is decoded).</summary>
    bool HasFrame { get; }

    /// <summary>Takes a new video (stops the old one; nothing plays until <see cref="Play"/>).</summary>
    void Open(PlaybackSource source);

    /// <summary>Plays from <paramref name="fromMs"/>.</summary>
    void Play(long fromMs);

    /// <summary>Pauses and returns the position (play again continues from it).</summary>
    long Pause();

    /// <summary>Stops (the position stays where it was).</summary>
    void Stop();

    /// <summary>Shows the single picture at <paramref name="atMs"/> (paused seek, first picture).</summary>
    void ShowFrame(long atMs);

    /// <summary>Copies the newest frame into a bitmap's memory; false before the first frame.</summary>
    bool CopyLatest(IntPtr destination, int rowBytes, out long positionMs);

    /// <summary>Drops the newest-frame buffer (the player was closed); the next play or paused seek makes it again.</summary>
    void ReleaseFrame();
}
