namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanBeat"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanBeat
{
    /// <summary>The narration sentence of the scene this beat belongs to (1-based).</summary>
    int Sentence { get; }

    /// <summary>Start, seconds in the video (the app's).</summary>
    double Start { get; }

    /// <summary>Length, seconds (the app's).</summary>
    double Duration { get; }

    /// <summary>The camera of this beat (null = it stays where it is).</summary>
    PlanCamera? Camera { get; }

    /// <summary>What happens.</summary>
    List<PlanAction> Actions { get; }
}
