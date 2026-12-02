namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanCamera"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanCamera
{
    /// <summary>The id of an anchor or a box.</summary>
    string Focus { get; }

    /// <summary>Zoom, 1 to 2.2.</summary>
    double Zoom { get; }

    /// <summary>The GSAP ease of the move (F9, 0.1.42; one of <see cref="PlanEases.All"/>, checked by <see cref="PlanMotion"/>); empty in a plan made before, which moves on <see cref="PlanEases.Classic"/> as it did.</summary>
    string Ease { get; }
}
