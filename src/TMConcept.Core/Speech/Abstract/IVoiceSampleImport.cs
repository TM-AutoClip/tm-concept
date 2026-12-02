namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="VoiceSampleImport"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IVoiceSampleImport
{
    /// <summary>See <see cref="VoiceSampleImport.Sample"/>.</summary>
    VoiceSampleInfo? Sample { get; }

    /// <summary>See <see cref="VoiceSampleImport.Problem"/>.</summary>
    string Problem { get; }
}
