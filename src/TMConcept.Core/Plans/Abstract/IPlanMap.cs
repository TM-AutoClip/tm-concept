namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanMap"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanMap
{
    /// <summary>West, south, east, north (degrees).</summary>
    List<double> Region { get; }
}
