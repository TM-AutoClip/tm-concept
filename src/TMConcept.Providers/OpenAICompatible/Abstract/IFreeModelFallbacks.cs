namespace TMConcept.Providers.OpenAICompatible;

/// <summary>
/// The models a request to a free model may fall back to (plan 0.1.97, OpenRouter's <c>models</c> array): only free ones, so a request to a
/// free model never ends on a paid model (OpenRouter bills the model that answered).
/// </summary>
public interface IFreeModelFallbacks
{
    /// <summary>The free models to try after <paramref name="model"/>, in order; empty when <paramref name="model"/> is not free.</summary>
    IReadOnlyList<string> After(string model);
}
