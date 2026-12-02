namespace TMConcept.Core.Playback;

/// <summary>The contract of <see cref="PlaybackClock"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IPlaybackClock
{
    /// <summary>Starts at <paramref name="startMs"/>; <paramref name="playedBytes"/> reads the device (null = no sound, wall clock).</summary>
    void Start(long startMs, Func<long>? playedBytes);

    /// <summary>The sound stream ended after <paramref name="totalBytes"/> bytes (from here on the clock may pass the sound).</summary>
    void SoundEnded(long totalBytes);

    /// <summary>Stops the clock where it is and returns that position.</summary>
    long Freeze();

    /// <summary>Current position (ms of the video).</summary>
    double PositionMs { get; }
}
