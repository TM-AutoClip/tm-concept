using TMConcept.Core.Costs;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityCostLine"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityCostLine
{
    /// <summary>See <see cref="QualityCostLine.Step"/>.</summary>
    string Step { get; }

    /// <summary>See <see cref="QualityCostLine.Cost"/>.</summary>
    CostEstimate Cost { get; }
}
