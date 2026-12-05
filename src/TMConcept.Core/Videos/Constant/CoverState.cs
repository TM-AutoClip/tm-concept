namespace TMConcept.Core.Videos;

/// <summary>
/// A video's cover (plan 0.1.93, <see cref="VideoRecord.CoverState"/>; stored as a number, a new value goes at the end).
/// </summary>
public enum CoverState
{
    /// <summary>No cover was asked for (no cover models chosen; every video made before 0.1.93).</summary>
    None,

    /// <summary>The cover is in the version folder (<see cref="VideoRecord.CoverPath"/>).</summary>
    Made,

    /// <summary>The cover could not be made: the video is coverless (the failure is in the log; the video itself is fine).</summary>
    Failed,
}
