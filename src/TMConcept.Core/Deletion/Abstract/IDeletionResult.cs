namespace TMConcept.Core.Deletion;

/// <summary>The read side of <see cref="DeletionResult"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDeletionResult
{
    /// <summary>See <see cref="DeletionResult.Deleted"/>.</summary>
    int Deleted { get; }

    /// <summary>See <see cref="DeletionResult.Freed"/>.</summary>
    long Freed { get; }

    /// <summary>See <see cref="DeletionResult.Failed"/>.</summary>
    IReadOnlyList<DeletionFailure> Failed { get; }

    /// <summary>Whether everything went.</summary>
    bool Complete { get; }
}
