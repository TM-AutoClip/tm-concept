namespace TMConcept.Core.Music;

/// <summary>
/// What a generated piece will be (S2, 28 Nov 2026; the static price rules until then): the seconds really asked of the model and what they cost.
/// </summary>
/// <param name="Seconds">The length asked (a model with a fixed piece length makes that; a shorter piece is looped, never a second one made).</param>
/// <param name="Usd">What the piece costs (0 for a local model).</param>
/// <param name="Exact">Whether <paramref name="Usd"/> is exact (a price per piece) or worked out from the length (a price per minute).</param>
public sealed record MusicEstimate(int Seconds, decimal Usd, bool Exact) : IMusicEstimate;
