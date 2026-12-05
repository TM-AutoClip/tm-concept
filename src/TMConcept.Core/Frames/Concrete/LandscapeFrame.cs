namespace TMConcept.Core.Frames;

/// <summary>A wide picture (YouTube; 1920×1080): wide shots, rows and left-to-right flows that use the width.</summary>
public sealed class LandscapeFrame : FrameShapeBase
{
    /// <inheritdoc />
    public override Profiles.VideoFormat Format => Profiles.VideoFormat.Horizontal;

    /// <inheritdoc />
    public override int SecondsMax => Profiles.ProfileLimits.SecondsMax;

    /// <inheritdoc />
    public override int SecondsStandard => Profiles.ProfileLimits.HorizontalSecondsStandard;

    /// <inheritdoc />
    protected override int ReadSeconds(Profiles.IProfile profile) => profile.TargetSecondsHorizontal;

    /// <inheritdoc />
    protected override void StoreSeconds(Profiles.Profile profile, int seconds) => profile.TargetSecondsHorizontal = seconds;

    /// <inheritdoc />
    public override string Key => "horizontal";

    /// <inheritdoc />
    protected override (int Width, int Height) FullSize => (1920, 1080);

    /// <inheritdoc />
    protected override string EnglishVideoName => "horizontal video";

    /// <inheritdoc />
    protected override string TurkishVideoName => "yatay video";

    /// <inheritdoc />
    protected override string Words => "a wide 16:9 landscape frame";

    /// <inheritdoc />
    protected override string PlanLayout =>
        "Use the width: diagram boxes in a row or two rows from left to right, timelines running left to right, two compared things side "
        + "by side, a map region wider than it is tall (an east-west journey fills the frame).";

    /// <inheritdoc />
    protected override string CodeLayout =>
        "Lay each scene out across the width (rows, left-to-right timelines, side-by-side comparisons, a wide picture with text beside it); "
        + "never stack everything in a narrow centre column with empty sides.";

    /// <inheritdoc />
    public override string ImageLine =>
        "Every image is a wide 16:9 landscape: compose a wide or establishing shot with the scene spread across the width, the main subject "
        + "may stand off centre (rule of thirds); keep the lower fifth calm, subtitles may cover it.";

    /// <inheritdoc />
    public override bool Fits(int width, int height) => width > height;
}
