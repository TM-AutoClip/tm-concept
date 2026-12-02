using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The contract of <see cref="ConceptOutputBudget"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IConceptOutputBudget
{
    /// <summary>Expected visible output tokens of one concept.</summary>
    long TokensPerConcept(string language, int seconds);

    /// <summary>max_tokens of a batch with <paramref name="model"/>: <see cref="Ceiling"/>, or the model's limit when it is smaller.</summary>
    int MaxOutputTokens(Models.CatalogModel model);

    /// <summary>
    /// Concepts per batch: as many as fit <paramref name="maxTokens"/> when each takes <paramref name="perConceptHigh"/> output tokens (the
    /// high end, thinking included), at least 1 and at most <see cref="ConceptLimits.BatchSize"/>.
    /// </summary>
    int BatchSize(int maxTokens, double perConceptHigh);

    /// <summary>
    /// The whole output (thinking included) as a multiple of the visible text, low and high end, by effort. A model without effort levels
    /// thinks little or not at all. "Automatic" (empty) counts as high: that is the default of the Claude models. Measured on 8 Nov 2026:
    /// Sonnet 5.5 at high spent about 4–6× the visible text.
    /// </summary>
    (double Low, double High) ThinkingShare(Models.CatalogModel model, string effort);
}
