using System.Buffers.Binary;

namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="SampleLayout"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISampleLayout
{
    /// <summary>Samples per second (per channel).</summary>
    int Rate { get; }

    /// <summary>Channels, interleaved.</summary>
    int Channels { get; }

    /// <summary>Bytes of one sample of one channel.</summary>
    int SampleBytes { get; }

    /// <summary>32-bit float samples (else 16-bit PCM).</summary>
    bool Float { get; }
}
