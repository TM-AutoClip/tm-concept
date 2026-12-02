namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanPart"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanPart
{
    /// <summary>See <see cref="PlanPart.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="PlanPart.Parts"/>.</summary>
    int Parts { get; }

    /// <summary>See <see cref="PlanPart.Start"/>.</summary>
    int Start { get; }

    /// <summary>See <see cref="PlanPart.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="PlanPart.Total"/>.</summary>
    int Total { get; }

    /// <summary>The video's number of the part's first scene (from 1).</summary>
    int First { get; }

    /// <summary>The video's number of the part's last scene.</summary>
    int Last { get; }
}
