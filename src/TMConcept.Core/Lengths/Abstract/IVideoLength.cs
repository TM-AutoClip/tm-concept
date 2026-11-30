namespace TMConcept.Core.Lengths;

/// <summary>
/// What a video's length means for its scenes and prompts, in one place (release 4, report "concept-konu-istem-yatay" §5.2 B, the developer's
/// decision 8 of 29 Nov 2026: long horizontal videos of 8-15 minutes): the scene target (seconds of narration per scene, the longest scene, the
/// check's tolerance), the words of the prompt files' <c>@length_&lt;key&gt;</c> line (chapters and pacing of a long video; nothing for a short
/// one), the scenes one plan call writes and the plan prompt's length line. A short video (up to <see cref="Profiles.ProfileLimits.ShortSecondsMax"/>)
/// stays exactly as before. A new length (a 30-minute documentary) is a new class registered in DI and read through
/// <see cref="IVideoLengthCatalog"/>; nothing branches on the length.
/// </summary>
public interface IVideoLength
{
    /// <summary>The length's key: the prompt files' <c>@length_&lt;key&gt;</c> line and the log ("short", "long").</summary>
    string Key { get; }

    /// <summary>The shortest target length (seconds) this length is made for; the catalog takes the longest length whose start is reached.</summary>
    int FromSeconds { get; }

    /// <summary>Seconds of narration per scene the concept prompt aims at.</summary>
    double SecondsPerScene { get; }

    /// <summary>The longest narration of one scene, in estimated seconds (one picture cannot carry more).</summary>
    double MaxSceneSeconds { get; }

    /// <summary>The share of the target scene count that may be missing before the check refuses (at least one scene).</summary>
    double ToleranceShare { get; }

    /// <summary>
    /// The most scenes one scene plan call writes: a longer video is planned in parts of about this many scenes (each part one call with the
    /// same cached system text), so no answer is cut at the plan call's output budget.
    /// </summary>
    int PlanScenesPerCall { get; }

    /// <summary>
    /// The plan prompt's length line for a video of <paramref name="seconds"/> (one line without a line break; empty = the plan prompt says
    /// nothing about the length, as for every short video).
    /// </summary>
    string PlanLine(double seconds);
}
