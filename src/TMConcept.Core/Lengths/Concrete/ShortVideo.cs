namespace TMConcept.Core.Lengths;

/// <summary>
/// A short video (Shorts, Reels, TikTok and a short horizontal one; up to <see cref="Profiles.ProfileLimits.ShortSecondsMax"/>): the numbers of
/// 20 Nov 2026 (one scene every 12-15 s, at most 25 s of narration in one picture), one plan call for the whole video and no length line in
/// any prompt, so every short video is made exactly as before release 4.
/// </summary>
public sealed class ShortVideo : VideoLengthBase
{
    /// <inheritdoc />
    public override string Key => "short";

    /// <inheritdoc />
    public override int FromSeconds => 0;

    /// <inheritdoc />
    public override double SecondsPerScene => 13.5;

    /// <inheritdoc />
    public override double MaxSceneSeconds => 25;

    /// <inheritdoc />
    public override int PlanScenesPerCall => Scenes.SceneLimits.MaxScenes;
}
