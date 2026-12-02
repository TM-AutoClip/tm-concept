using TMConcept.Core.Costs;

namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="WorkEstimate"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IWorkEstimate
{
    /// <summary>See <see cref="WorkEstimate.Calls"/>.</summary>
    int Calls { get; }

    /// <summary>See <see cref="WorkEstimate.Cost"/>.</summary>
    CostEstimate Cost { get; }

    /// <summary>See <see cref="WorkEstimate.TimeMin"/>.</summary>
    TimeSpan TimeMin { get; }

    /// <summary>See <see cref="WorkEstimate.TimeMax"/>.</summary>
    TimeSpan TimeMax { get; }

    /// <summary>See <see cref="WorkEstimate.Local"/>.</summary>
    bool Local { get; }
}
