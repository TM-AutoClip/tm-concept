namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanItem"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanItem
{
    /// <summary>The scene's number (1-based).</summary>
    int Scene { get; }

    /// <summary>The drawer's plan (base, points, beats).</summary>
    RenderPlan Plan { get; }
}
