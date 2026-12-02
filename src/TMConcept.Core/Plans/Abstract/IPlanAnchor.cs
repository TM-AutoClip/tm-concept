namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanAnchor"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanAnchor
{
    /// <summary>Id the actions use.</summary>
    string Id { get; }

    /// <summary>Short label, in the video's language (may be empty).</summary>
    string Label { get; }

    /// <summary>What to look for in the scene's image, in English ("the rope bridge"); empty on maps and diagrams.</summary>
    string Find { get; }

    /// <summary>Longitude (map scenes).</summary>
    double? Lon { get; }

    /// <summary>Latitude (map scenes).</summary>
    double? Lat { get; }

    /// <summary>Across the frame, 0 = left, 1 = right (image scenes).</summary>
    double? X { get; }

    /// <summary>Down the frame, 0 = top, 1 = bottom (image scenes).</summary>
    double? Y { get; }
}
