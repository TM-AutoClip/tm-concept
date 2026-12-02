namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="VoiceSample"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IVoiceSample
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>The name the user gave it ("My voice").</summary>
    string Name { get; }

    /// <summary>The WAV file (mono, 16-bit, <see cref="VoiceSampleLimits.SampleRate"/> Hz, at most <see cref="VoiceSampleLimits.MaxSeconds"/> s).</summary>
    byte[] Wav { get; }

    /// <summary>Length in milliseconds.</summary>
    long DurationMs { get; }

    /// <summary>SHA-256 of <see cref="Wav"/> (hex), so the same recording is not added twice.</summary>
    string Sha256 { get; }

    /// <summary>Added (UTC).</summary>
    DateTimeOffset AddedAtUtc { get; }
}
