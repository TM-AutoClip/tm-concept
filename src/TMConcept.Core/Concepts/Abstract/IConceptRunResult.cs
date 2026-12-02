using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptRunResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptRunResult
{
    /// <summary>See <see cref="ConceptRunResult.Run"/>.</summary>
    Run Run { get; }

    /// <summary>See <see cref="ConceptRunResult.Accepted"/>.</summary>
    IReadOnlyList<Concept> Accepted { get; }

    /// <summary>See <see cref="ConceptRunResult.RejectedDuplicates"/>.</summary>
    int RejectedDuplicates { get; }

    /// <summary>See <see cref="ConceptRunResult.Problems"/>.</summary>
    int Problems { get; }

    /// <summary>See <see cref="ConceptRunResult.ErrorCode"/>.</summary>
    string ErrorCode { get; }

    /// <summary>See <see cref="ConceptRunResult.ErrorDetail"/>.</summary>
    string ErrorDetail { get; }

    /// <summary>See <see cref="ConceptRunResult.SemanticSkipped"/>.</summary>
    int SemanticSkipped { get; }

    /// <summary>How many are missing from the requested count (duplicates thrown away or a stopped run). Idea runs offer "Fill the missing" with it; a topic run does not need it: its unreached topics simply stay ticked.</summary>
    int Missing { get; }

    /// <summary>Kept concepts whose scenes still fail <see cref="ConceptSceneCheck"/> after their one repair (the page warns; approving one asks first).</summary>
    int ScenesMissing { get; }
}
