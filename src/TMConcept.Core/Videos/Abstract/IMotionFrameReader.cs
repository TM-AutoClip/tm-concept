namespace TMConcept.Core.Videos;

/// <summary>Reads a rendered video's small grey frames into a motion series (code layout: callers depend on this contract).</summary>
public interface IMotionFrameReader
{
    /// <summary>Adds the next frame (exactly <see cref="FrameBytes"/> bytes).</summary>
    void Add(ReadOnlySpan<byte> frame);

    /// <summary>Every frame of <paramref name="stream"/> (a last part shorter than a frame is left out).</summary>
    Task AddAllAsync(Stream stream, CancellationToken cancellationToken);

    /// <summary>What was read so far.</summary>
    MotionSeries Series();
}
