using System.Globalization;

namespace TMConcept.Core.Duplicates;

/// <summary>The read side of <see cref="DuplicateResult"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDuplicateResult
{
    /// <summary>See <see cref="DuplicateResult.Kind"/>.</summary>
    DuplicateKind Kind { get; }

    /// <summary>See <see cref="DuplicateResult.Similarity"/>.</summary>
    double Similarity { get; }

    /// <summary>See <see cref="DuplicateResult.OtherId"/>.</summary>
    Guid? OtherId { get; }

    /// <summary>See <see cref="DuplicateResult.OtherNumber"/>.</summary>
    int OtherNumber { get; }

    /// <summary>See <see cref="DuplicateResult.OtherTitle"/>.</summary>
    string OtherTitle { get; }

    /// <summary>Whether the concept is kept.</summary>
    bool Accepted { get; }

    /// <summary>
    /// Language-neutral note stored with the concept (the interface turns it into text): <c>similar:212:0.71</c>,
    /// <c>continuation:7</c>, empty when new.
    /// </summary>
    string Code { get; }
}
