using TMConcept.Core.Models;

namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="ModelSpeedRates"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IModelSpeedRates
{
    /// <summary>See <see cref="ModelSpeedRates.LatencySeconds"/>.</summary>
    double LatencySeconds { get; }

    /// <summary>See <see cref="ModelSpeedRates.PromptTokensPerSecond"/>.</summary>
    double PromptTokensPerSecond { get; }

    /// <summary>See <see cref="ModelSpeedRates.OutputTokensPerSecond"/>.</summary>
    double OutputTokensPerSecond { get; }

    /// <summary>See <see cref="ModelSpeedRates.Provider"/>.</summary>
    ProviderCode Provider { get; }

    /// <summary>See <see cref="ModelSpeedRates.OnGraphicsCard"/>.</summary>
    bool OnGraphicsCard { get; }
}
