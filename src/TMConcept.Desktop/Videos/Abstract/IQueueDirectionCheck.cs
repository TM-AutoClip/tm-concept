using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// Group audit "yön" (5 Dec 2026): the queue keeps the videos of every direction and each is made with its own direction's template and
/// models (plan 0.1.92), but the page's checklist and <see cref="IVideoChecks.MissingChoice"/> look only at the direction shown on top. This
/// says, before anything is made or paid for, what a direction of the queued videos other than the shown one still lacks (a template, a code
/// model: the same two required choices), so a mixed queue is not started only for its videos of the other direction to fail one by one.
/// </summary>
public interface IQueueDirectionCheck
{
    /// <summary>
    /// What <paramref name="items"/> of <paramref name="profileId"/> still need in a direction other than the shown one, naming that
    /// direction; null when every such direction has its template and code model (or every item is in the shown direction).
    /// </summary>
    Task<string?> MissingAsync(Guid profileId, IReadOnlyList<IQueueItem> items, CancellationToken cancellationToken);

    /// <summary>
    /// Plan 0.1.94: with "Kapak da üret" on, a warning naming a direction of <paramref name="items"/> other than the shown one that lacks a
    /// cover text or a cover image model (its videos are made without a cover; the queue is not held up for it); null when the box is off or
    /// every such direction has both.
    /// </summary>
    Task<string?> CoverGapAsync(Guid profileId, IReadOnlyList<IQueueItem> items, CancellationToken cancellationToken);
}
