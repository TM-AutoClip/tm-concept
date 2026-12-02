namespace TMConcept.Core.Deletion;

/// <summary>The read side of <see cref="DeletionPlan"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDeletionPlan
{
    /// <summary>See <see cref="DeletionPlan.Concepts"/>.</summary>
    int Concepts { get; }

    /// <summary>See <see cref="DeletionPlan.Videos"/>.</summary>
    int Videos { get; }

    /// <summary>See <see cref="DeletionPlan.Documents"/>.</summary>
    int Documents { get; }

    /// <summary>See <see cref="DeletionPlan.Bytes"/>.</summary>
    long Bytes { get; }
}
