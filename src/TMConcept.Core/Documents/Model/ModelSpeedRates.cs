using TMConcept.Core.Models;

namespace TMConcept.Core.Documents;

/// <summary>
/// How fast a model is assumed to work, for a time estimate only (0.1.24): seconds before an answer starts, prompt tokens read per second,
/// answer tokens written per second; the model's provider (whether it runs here is its <see cref="ProviderCode.RunsHere"/>, code layout 3: no
/// copy of its own) and, for a model that runs here, whether it is thought to fit on the graphics card.
/// </summary>
public sealed record ModelSpeedRates(double LatencySeconds, double PromptTokensPerSecond, double OutputTokensPerSecond, ProviderCode Provider, bool OnGraphicsCard)
    : IModelSpeedRates;
