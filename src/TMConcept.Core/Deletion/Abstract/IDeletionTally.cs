namespace TMConcept.Core.Deletion;

/// <summary>The contract of <see cref="DeletionTally"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IDeletionTally
{
    /// <summary>Records deleted.</summary>
    int Deleted { get; set; }

    /// <summary>Bytes freed.</summary>
    long Freed { get; set; }

    /// <summary>What could not be removed.</summary>
    List<DeletionFailure> Failed { get; }
}
