using TMConcept.Core.Render;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>The contract of <see cref="QualityRules"/>: the rules of the quality modes (F11 + F14, 0.1.50).</summary>
public interface IQualityRules
{
    /// <summary>The template's quality mode (none = <see cref="QualityMode.Fast"/>).</summary>
    QualityMode Mode(IProductionSettings? style);

    /// <summary>Whether the mode reviews at all.</summary>
    bool Reviews(IProductionSettings? style);

    /// <summary>Whether the mode repairs (careful).</summary>
    bool Repairs(IProductionSettings? style);

    /// <summary>The frames of the review sheet, in time order (at most <paramref name="max"/>).</summary>
    IReadOnlyList<QualityFrame> Moments(RenderInput input, int max = QualityLimits.MaxFrames);

    /// <summary>The findings that count in <paramref name="round"/> (after the polish rounds only blockers).</summary>
    IReadOnlyList<QualityFinding> Counted(IReadOnlyList<QualityFinding> findings, int round);

    /// <summary>The scenes of <paramref name="findings"/>, each once, in order.</summary>
    IReadOnlyList<int> Scenes(IEnumerable<QualityFinding> findings);

    /// <summary>The warnings a report gives.</summary>
    IReadOnlyList<string> Warnings(QualityReport? report);
}
