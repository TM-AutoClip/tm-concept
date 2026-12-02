using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>What a concept run's calls cost (0.1.88, big classes 3: moved unchanged out of <see cref="ConceptGenerator"/>).</summary>
public sealed class ConceptRunCharge(ICostCalculator costs) : IConceptRunCharge
{
    /// <inheritdoc />
    public void Charge(Run run, ConceptRequest request, ChatUsage usage, decimal? reported)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(usage);
        run.InputTokens += usage.Input;
        run.CachedTokens += usage.CacheRead;
        run.CacheWriteTokens += usage.CacheWrite;
        run.OutputTokens += usage.Output;
        run.ActualUsd += costs.Exact(request.Model.Model, usage, reported);
    }

    /// <inheritdoc />
    public void ChargeCanceled(Run run, ConceptRequest request, string system, string user)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(request);
        var input = costs.Tokens(system, request.Profile.ContentLanguage) + costs.Tokens(user, request.Profile.ContentLanguage);
        run.InputTokens += input;
        run.ActualUsd += costs.Exact(request.Model.Model, new ChatUsage(input, 0, 0, 0));
        run.CostExact = false;
    }
}
