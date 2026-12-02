using TMConcept.Core.Costs;

namespace TMConcept.Desktop.Concepts;

/// <summary>The read side of <see cref="RunPrice"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRunPrice
{
    /// <summary>See <see cref="RunPrice.ModelName"/>.</summary>
    string ModelName { get; }

    /// <summary>See <see cref="RunPrice.Estimate"/>.</summary>
    CostEstimate Estimate { get; }

    /// <summary>See <see cref="RunPrice.Backfill"/>.</summary>
    int Backfill { get; }
}
