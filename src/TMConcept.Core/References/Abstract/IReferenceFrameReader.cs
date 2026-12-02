using TMConcept.Core.Videos;

namespace TMConcept.Core.References;

/// <summary>The contract of <see cref="ReferenceFrameReader"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IReferenceFrameReader
{
    /// <summary>Adds the next frame (exactly <see cref="FrameBytes"/> bytes).</summary>
    void Add(ReadOnlySpan<byte> frame);

    /// <summary>Every frame of <paramref name="stream"/> (a last part shorter than a frame is left out).</summary>
    Task AddAllAsync(Stream stream, CancellationToken cancellationToken);

    /// <summary>What was read so far.</summary>
    ReferenceFrameSeries Series();
}
