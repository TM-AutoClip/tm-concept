namespace TMConcept.Core.Music;

/// <summary>How an asked length is made (music 1; <see cref="IMusicLengthPlanner"/>).</summary>
/// <param name="Seconds">The length the result has (seconds).</param>
/// <param name="Pieces">The seconds asked of each piece, in order.</param>
/// <param name="CrossfadeSeconds">The cross-fade between two pieces (seconds).</param>
/// <param name="Joins">The pieces are joined, or the single piece is measured and may get more.</param>
public sealed record MusicLengthPlan(int Seconds, IReadOnlyList<int> Pieces, double CrossfadeSeconds, bool Joins) : IMusicLengthPlan;
