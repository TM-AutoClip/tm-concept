namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanNode"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanNode
{
    /// <summary>Id.</summary>
    string Id { get; }

    /// <summary>Short label, in the video's language.</summary>
    string Label { get; }

    /// <summary>Centre, 0 = left, 1 = right.</summary>
    double X { get; }

    /// <summary>Centre, 0 = top, 1 = bottom.</summary>
    double Y { get; }
}
