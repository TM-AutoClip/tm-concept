namespace TMConcept.Core.Deletion;

/// <summary>The read side of <see cref="DeletionFailure"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDeletionFailure
{
    /// <summary>See <see cref="DeletionFailure.Path"/>.</summary>
    string Path { get; }

    /// <summary>See <see cref="DeletionFailure.Reason"/>.</summary>
    string Reason { get; }
}
