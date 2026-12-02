namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="AccountVoiceRefresh"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAccountVoiceRefresh
{
    /// <summary>See <see cref="AccountVoiceRefresh.Ok"/>.</summary>
    bool Ok { get; }

    /// <summary>See <see cref="AccountVoiceRefresh.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="AccountVoiceRefresh.Code"/>.</summary>
    string Code { get; }
}
