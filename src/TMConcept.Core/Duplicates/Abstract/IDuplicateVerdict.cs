namespace TMConcept.Core.Duplicates;

/// <summary>The read side of <see cref="DuplicateVerdict"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDuplicateVerdict
{
    /// <summary>See <see cref="DuplicateVerdict.Subject"/>.</summary>
    DuplicateSubject Subject { get; }

    /// <summary>See <see cref="DuplicateVerdict.Result"/>.</summary>
    DuplicateResult Result { get; }
}
