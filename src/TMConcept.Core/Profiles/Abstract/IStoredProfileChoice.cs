namespace TMConcept.Core.Profiles;

/// <summary>The read side of <see cref="StoredProfileChoice"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IStoredProfileChoice
{
    /// <summary>The profile.</summary>
    Guid ProfileId { get; }

    /// <summary>The stored JSON.</summary>
    string Json { get; }
}
