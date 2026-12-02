namespace TMConcept.Core.Videos;

/// <summary>
/// The review rounds of the quality modes (code layout 2: a service from DI; was a static class): review, repair what counts, review again, and why it stopped.
/// </summary>
public interface IQualityLoop
{
    /// <summary>
    /// Runs the rounds. <paramref name="review"/> gets the round's number and returns every finding (null: the review could not run);
    /// <paramref name="repair"/> (null: a report only) gets the counted findings and the round, and returns the scenes it repaired.
    /// </summary>
    Task<(List<QualityRound> Rounds, string Stop)> RunAsync(Func<int, CancellationToken, Task<IReadOnlyList<QualityFinding>?>> review, Func<IReadOnlyList<QualityFinding>, int, CancellationToken, Task<IReadOnlyList<int>>>? repair, CancellationToken cancellationToken, int maxRounds = QualityLimits.MaxRounds);
}
