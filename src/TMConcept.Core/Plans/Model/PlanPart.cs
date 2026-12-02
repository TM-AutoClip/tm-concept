namespace TMConcept.Core.Plans;

/// <summary>
/// One part of a long video's scene plan (release 4, <see cref="PlanParts"/>): the part's number (from 1) of <paramref name="Parts"/>, the index of
/// its first scene in the video (from 0), its scene count and the video's scene count. The part's call numbers its scenes from 1; the planner
/// moves them to their place afterwards.
/// </summary>
public sealed record PlanPart(int Number, int Parts, int Start, int Count, int Total) : IPlanPart
{
    /// <summary>The video's number of the part's first scene (from 1).</summary>
    public int First => Start + 1;

    /// <summary>The video's number of the part's last scene.</summary>
    public int Last => Start + Count;
}
