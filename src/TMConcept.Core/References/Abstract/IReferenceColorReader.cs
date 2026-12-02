namespace TMConcept.Core.References;

/// <summary>The contract of <see cref="ReferenceColorReader"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IReferenceColorReader
{
    /// <summary>Frames read.</summary>
    int Frames { get; }

    /// <summary>Adds the next frame (exactly <see cref="FrameBytes"/> bytes).</summary>
    void Add(ReadOnlySpan<byte> frame);

    /// <summary>Every frame of <paramref name="stream"/> (a last part shorter than a frame is left out).</summary>
    Task AddAllAsync(Stream stream, CancellationToken cancellationToken);

    /// <summary>The colour read so far; null before the first frame.</summary>
    ReferenceColors? Result();
}
