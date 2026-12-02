using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// The words of a failure (<see cref="IVideoFailureText"/>): a queue row's error is the reason of its last failure, with the spent line when
/// the subclass says it is told; a subclass writes both.
/// </summary>
public abstract class VideoFailureTextBase : IVideoFailureText
{
    /// <inheritdoc />
    public abstract string Reason(string code, string detail, decimal spentUsd);

    /// <inheritdoc />
    public string Of(QueueItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var reason = Reason(item.LastErrorCode, item.LastErrorDetail, item.FailedUsd);
        return SaysSpent(item) ? reason + " " + Spent(item.FailedUsd) : reason;
    }

    /// <summary>Whether the row adds what the failed tries paid (not when nothing was paid, or the reason names it already).</summary>
    protected abstract bool SaysSpent(QueueItem item);

    /// <summary>The spent line.</summary>
    protected abstract string Spent(decimal usd);
}
