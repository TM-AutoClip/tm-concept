using System.Globalization;

namespace TMConcept.Core.Lengths;

/// <summary>
/// A long horizontal video (release 4, the developer's decision 8 of 29 Nov 2026: 8-15 minute YouTube videos; from just past the short limit
/// to <see cref="Profiles.ProfileLimits.SecondsMax"/>). A scene carries a little more narration (about 18 s, at most 32 s: a documentary
/// holds a picture longer than a Short, and every scene is one paid picture, so 15 minutes are about 50 pictures instead of 67); the concept
/// and topic prompts get the chapter structure (the prompt files' <c>@length_long</c> line); the plan is written in parts of
/// <see cref="PlanScenesPerCall"/> scenes (one part has about as many scenes as a three-minute video, so each answer stays as long as
/// before) and its system text keeps one visual language across the parts.
/// </summary>
public sealed class LongVideo : VideoLengthBase
{
    /// <inheritdoc />
    public override string Key => "long";

    /// <inheritdoc />
    public override int FromSeconds => Profiles.ProfileLimits.ShortSecondsMax + 1;

    /// <inheritdoc />
    public override double SecondsPerScene => 18;

    /// <inheritdoc />
    public override double MaxSceneSeconds => 32;

    /// <inheritdoc />
    public override int PlanScenesPerCall => 14;

    /// <inheritdoc />
    public override string PlanLine(double seconds) =>
        string.Create(CultureInfo.InvariantCulture, $"Length: a long video of about {Math.Max(1, Math.Round(seconds / 60))} minutes, told in chapters and ")
        + "planned in parts; keep one visual language through the whole film (the same colours, map and diagram conventions for the same "
        + "things in every part), give a chapter's first scene (its title card, the on-screen line names the chapter) a \"title\" base or a "
        + "calm wide picture, never use the same base more than three scenes in a row, keep the camera calmer inside a chapter and livelier at "
        + "its turns, and do not explain again what earlier scenes already showed.";
}
