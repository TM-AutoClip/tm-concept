namespace TMConcept.Core.Playback;

/// <summary>The audio–video sync rule of the player (<see cref="FrameScheduler"/>; code layout 3, 0.1.86: was a static class).</summary>
public interface IFrameScheduler
{
    /// <summary>The decision for a frame at <paramref name="frameMs"/> when the clock says <paramref name="clockMs"/>.</summary>
    FrameDecision Decide(double frameMs, double clockMs, double frameLengthMs);

    /// <summary>Time of frame <paramref name="index"/> of a stream that starts at <paramref name="startMs"/>.</summary>
    double FrameTime(long startMs, long index, int fps);

    /// <summary>The picture rate the player decodes: the video's own, at most <see cref="PlaybackFormat.MaxFps"/>, at least 10.</summary>
    int Fps(double videoFps);

    /// <summary>The decoded picture size: the video's aspect inside <paramref name="maxSide"/>, even numbers (needed by the scaler).</summary>
    (int Width, int Height) Size(int videoWidth, int videoHeight, int maxSide = PlaybackFormat.MaxSide);
}
