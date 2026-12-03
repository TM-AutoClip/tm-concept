namespace TMConcept.Core.Music;

/// <summary>
/// What a generated piece will be (S2, 28 Nov 2026; the static price rules until then): the seconds really asked of the model and what they cost
/// (music 1: of all its pieces, <see cref="Pieces"/>).
/// </summary>
/// <param name="Seconds">The length made (several pieces joined when the model's longest is shorter; one piece of a model that does not join).</param>
/// <param name="Usd">What the piece costs (0 for a local model).</param>
/// <param name="Exact">Whether <paramref name="Usd"/> is exact (a price per piece) or worked out from the length (a price per minute).</param>
public sealed record MusicEstimate(int Seconds, decimal Usd, bool Exact) : IMusicEstimate
{
    /// <summary>How many pieces are made for it (music 1; 1 = one piece).</summary>
    public int Pieces { get; init; } = 1;

    /// <inheritdoc />
    public bool Joins { get; init; }
}
