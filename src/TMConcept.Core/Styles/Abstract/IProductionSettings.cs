namespace TMConcept.Core.Styles;

/// <summary>How a video is produced (S1, 28 Nov 2026; the template's): who draws, the quality mode and the plan reviews.</summary>
public interface IProductionSettings
{
    /// <summary>Who draws the HyperFrames videos.</summary>
    SceneDrawer Drawer { get; }

    /// <summary>The quality mode.</summary>
    QualityMode Quality { get; }

    /// <summary>"Show the plan and wait for approval".</summary>
    bool PlanReview { get; }

    /// <summary>"One scene first" (only with <see cref="PlanReview"/>).</summary>
    bool FirstSceneReview { get; }
}
