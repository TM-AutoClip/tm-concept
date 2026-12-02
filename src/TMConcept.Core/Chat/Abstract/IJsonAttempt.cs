namespace TMConcept.Core.Chat;

/// <summary>The read side of <see cref="JsonAttempt{T}"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IJsonAttempt<T>
{
    /// <summary>See <see cref="JsonAttempt.Read"/>.</summary>
    T? Read { get; }

    /// <summary>See <see cref="JsonAttempt.Answer"/>.</summary>
    string Answer { get; }
}
