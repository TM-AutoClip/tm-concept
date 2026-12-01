using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Chat;

/// <summary>
/// The one retry rule for answers that must be JSON (0.1.17, the developer: weak local models may not return valid JSON): when an answer
/// cannot be read (even with <see cref="ModelJson"/>'s tolerance), the SAME request is sent again, a few more times; then a
/// <see cref="Providers.ProviderException"/> with code <c>parse</c> ("the answer could not be read") ends the work. Online and local models
/// alike. Each attempt is a full paid call: the caller counts its cost inside <c>attempt</c> (every attempt, also the unreadable ones). Every
/// unreadable attempt is logged with its number and its answer is kept masked (<see cref="Diagnostics.IFailedAnswerLog"/>, 0.1.77 G8).
/// </summary>
public interface IJsonAnswerRetry
{
    /// <summary>All attempts (the first and the ones after it).</summary>
    int Attempts { get; }

    /// <summary>
    /// Runs <paramref name="attempt"/> (its argument: the attempt's number, 1 to <see cref="Attempts"/>) until it returns a read answer. A
    /// provider error, a cut answer the caller rethrows and cancellation end it at once. <paramref name="what"/> names the work in the log
    /// ("Topic suggestions"); the lines go to <paramref name="logger"/> (the caller's).
    /// </summary>
    Task<T> RunAsync<T>(string what, Func<int, CancellationToken, Task<JsonAttempt<T>>> attempt, ILogger logger, CancellationToken cancellationToken)
        where T : class;
}
