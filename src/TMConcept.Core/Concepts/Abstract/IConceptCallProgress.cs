using TMConcept.Core.Chat;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptCallProgress"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptCallProgress
{
    /// <summary>See <see cref="ConceptCallProgress.Batch"/>.</summary>
    int Batch { get; }

    /// <summary>See <see cref="ConceptCallProgress.Batches"/>.</summary>
    int Batches { get; }

    /// <summary>See <see cref="ConceptCallProgress.Size"/>.</summary>
    int Size { get; }

    /// <summary>See <see cref="ConceptCallProgress.Call"/>.</summary>
    ChatProgress Call { get; }

    /// <summary>See <see cref="ConceptCallProgress.Ready"/>.</summary>
    int Ready { get; }
}
