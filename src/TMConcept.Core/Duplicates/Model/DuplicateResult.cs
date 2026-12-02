using System.Globalization;

namespace TMConcept.Core.Duplicates;

/// <summary>The heaviest match of a concept against the earlier ones.</summary>
public sealed record DuplicateResult(DuplicateKind Kind, double Similarity, Guid? OtherId, int OtherNumber, string OtherTitle) : IDuplicateResult
{
    /// <summary>No match.</summary>
    public static DuplicateResult None { get; } = new(DuplicateKind.New, 0, null, 0, string.Empty);

    /// <summary>
    /// The result as a mere similarity (release 3): a duplicate becomes "similar" with the same score and the same earlier concept, so it is
    /// kept with a badge; any other result stays as it is.
    /// </summary>
    public DuplicateResult Softened() => Kind == DuplicateKind.Duplicate ? this with { Kind = DuplicateKind.Similar } : this;

    /// <summary>
    /// The heavier of this and <paramref name="other"/>: the heavier kind, then (same kind, not new) the higher similarity; a tie keeps this one.
    /// </summary>
    public DuplicateResult Heavier(DuplicateResult other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return (int)other.Kind > (int)Kind || (other.Kind == Kind && Kind != DuplicateKind.New && other.Similarity > Similarity) ? other : this;
    }

    /// <summary>Whether the concept is kept.</summary>
    public bool Accepted => Kind != DuplicateKind.Duplicate;

    /// <summary>
    /// Language-neutral note stored with the concept (the interface turns it into text): <c>similar:212:0.71</c>,
    /// <c>continuation:7</c>, empty when new.
    /// </summary>
    public string Code => Kind switch
    {
        DuplicateKind.Similar => string.Create(CultureInfo.InvariantCulture, $"similar:{OtherNumber}:{Similarity:0.00}"),
        DuplicateKind.Continuation => string.Create(CultureInfo.InvariantCulture, $"continuation:{OtherNumber}"),
        DuplicateKind.Duplicate => string.Create(CultureInfo.InvariantCulture, $"duplicate:{OtherNumber}:{Similarity:0.00}"),
        _ => string.Empty,
    };
}
