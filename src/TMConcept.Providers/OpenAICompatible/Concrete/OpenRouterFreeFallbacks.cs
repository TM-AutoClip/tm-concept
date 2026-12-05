using TMConcept.Core.Models;

namespace TMConcept.Providers.OpenAICompatible;

/// <summary>
/// OpenRouter's free fallbacks (plan 0.1.97): a model of the last free list read (<see cref="IAccountModelList"/>, only <c>:free</c> models,
/// <see cref="OpenRouterFreeModels"/>) falls back only to other models of that list, at most <see cref="MostFallbacks"/>, in the list's order.
/// Any other model (a paid one) gets none: no <c>models</c> array is sent for it.
/// </summary>
public sealed class OpenRouterFreeFallbacks(IAccountModelList lists) : IFreeModelFallbacks
{
    /// <summary>The most models tried after the chosen one.</summary>
    public const int MostFallbacks = 2;

    /// <inheritdoc />
    public IReadOnlyList<string> After(string model)
    {
        if (string.IsNullOrEmpty(model) || !lists.Lists.TryGetValue(OpenRouterProvider.ProviderCode, out var free)
            || !free.Contains(model, StringComparer.Ordinal))
        {
            return [];
        }

        return [.. free.Where(id => !string.Equals(id, model, StringComparison.Ordinal)).Take(MostFallbacks)];
    }
}
