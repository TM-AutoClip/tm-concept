namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="ProductionGap"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IProductionGap
{
    /// <summary>See <see cref="ProductionGap.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="ProductionGap.Kind"/>.</summary>
    GapKind Kind { get; }

    /// <summary>See <see cref="ProductionGap.Detail"/>.</summary>
    string Detail { get; }
}
