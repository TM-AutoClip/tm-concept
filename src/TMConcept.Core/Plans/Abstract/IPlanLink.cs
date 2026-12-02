namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanLink"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanLink
{
    /// <summary>The id of one box.</summary>
    string From { get; }

    /// <summary>The id of the other box.</summary>
    string To { get; }
}
