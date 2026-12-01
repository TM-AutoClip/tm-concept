using Microsoft.Extensions.Logging;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Providers;

namespace TMConcept.Core.Chat;

/// <summary>The loop of <see cref="IJsonAnswerRetry"/>; a subclass gives the number of attempts.</summary>
public abstract class JsonAnswerRetryBase(IFailedAnswerLog failed) : IJsonAnswerRetry
{
    /// <inheritdoc />
    public abstract int Attempts { get; }

    /// <inheritdoc />
    public async Task<T> RunAsync<T>(string what, Func<int, CancellationToken, Task<JsonAttempt<T>>> attempt, ILogger logger,
        CancellationToken cancellationToken)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(attempt);
        ArgumentNullException.ThrowIfNull(logger);
        for (var number = 1; ; number++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await attempt(number, cancellationToken).ConfigureAwait(false);
            if (result.Read is { } read)
            {
                if (number > 1)
                {
                    logger.LogInformation("{What}: the answer of attempt {Attempt} could be read", what, number);
                }

                return read;
            }

            // The answer itself, masked, for a later look (G8): the log line only says that it could not be read.
            failed.Keep(what + " (attempt " + number.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")", result.Answer);
            if (number >= Attempts)
            {
                logger.LogError("{What}: no answer could be read as JSON in {Attempts} attempts; stopped (the answers are kept in logs/failed-answers)", what,
                    Attempts);
                throw new ProviderException($"The model's answer could not be read in {Attempts} attempts (no valid JSON).") { Code = "parse" };
            }

            logger.LogWarning("{What}: the answer of attempt {Attempt} ({Length} characters) could not be read as JSON; the same request is sent again ({Next} of {Attempts})",
                what, number, result.Answer.Length, number + 1, Attempts);
        }
    }
}
