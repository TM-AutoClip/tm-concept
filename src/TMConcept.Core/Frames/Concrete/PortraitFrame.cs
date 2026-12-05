namespace TMConcept.Core.Frames;

/// <summary>A tall picture (Shorts, Reels, TikTok; 1080×1920): one subject at a time, stacked top to bottom.</summary>
public sealed class PortraitFrame : FrameShapeBase
{
    /// <inheritdoc />
    public override Profiles.VideoFormat Format => Profiles.VideoFormat.Vertical;

    /// <inheritdoc />
    public override int SecondsMax => Profiles.ProfileLimits.ShortSecondsMax;

    /// <inheritdoc />
    public override int SecondsStandard => Profiles.ProfileLimits.VerticalSecondsStandard;

    /// <inheritdoc />
    protected override int ReadSeconds(Profiles.IProfile profile) => profile.TargetSecondsVertical;

    /// <inheritdoc />
    protected override void StoreSeconds(Profiles.Profile profile, int seconds) => profile.TargetSecondsVertical = seconds;

    /// <inheritdoc />
    public override string Key => "vertical";

    /// <inheritdoc />
    protected override (int Width, int Height) FullSize => (1080, 1920);

    /// <inheritdoc />
    protected override string EnglishVideoName => "vertical short video";

    /// <inheritdoc />
    protected override string TurkishVideoName => "dikey kısa video";

    /// <inheritdoc />
    protected override string Words => "a tall 9:16 portrait frame";

    /// <inheritdoc />
    protected override string PlanLayout =>
        "Stack things top to bottom: diagram boxes in a column (at most two side by side), timelines running downwards, a map region about "
        + "as tall as it is wide or taller so it fills the narrow frame.";

    /// <inheritdoc />
    protected override string CodeLayout =>
        "Stack each scene's content top to bottom and keep one main element per scene, centred; never squeeze a wide row of items across the narrow width.";

    /// <inheritdoc />
    public override string ImageLine =>
        "Every image is a tall 9:16 portrait: compose one main subject, centred and filling the height; no wide panoramas or groups spread "
        + "sideways (the sides would be lost).";

    /// <inheritdoc />
    public override bool Fits(int width, int height) => height >= width;
}
