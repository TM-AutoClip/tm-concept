namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="VoiceSampleInfo"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IVoiceSampleInfo
{
    /// <summary>See <see cref="VoiceSampleInfo.Id"/>.</summary>
    Guid Id { get; }

    /// <summary>See <see cref="VoiceSampleInfo.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="VoiceSampleInfo.DurationMs"/>.</summary>
    long DurationMs { get; }

    /// <summary>See <see cref="VoiceSampleInfo.AddedAtUtc"/>.</summary>
    DateTimeOffset AddedAtUtc { get; }
}
