namespace TMConcept.Core.Costs;

/// <summary>The read side of <see cref="CostEstimate"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ICostEstimate
{
    /// <summary>See <see cref="CostEstimate.MinUsd"/>.</summary>
    decimal MinUsd { get; }

    /// <summary>See <see cref="CostEstimate.MaxUsd"/>.</summary>
    decimal MaxUsd { get; }

    /// <summary>See <see cref="CostEstimate.InputTokens"/>.</summary>
    long InputTokens { get; }

    /// <summary>See <see cref="CostEstimate.OutputTokensMin"/>.</summary>
    long OutputTokensMin { get; }

    /// <summary>See <see cref="CostEstimate.OutputTokensMax"/>.</summary>
    long OutputTokensMax { get; }
}
