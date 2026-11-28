using System.Text.Json.Serialization;

namespace TMConcept.Core.Styles;

/// <summary>
/// A video's frozen settings (S1, 28 Nov 2026, B1 of the code layout report): the template copy (<see cref="Template"/>: identity and
/// production), the profile's look (<see cref="Look"/>) and music and reference (<see cref="Media"/>) as they were when the video started,
/// and the style the model chose for it (<see cref="Run"/>). Made only by <see cref="VideoSettingsBuilder"/> (copies, so a later edit of a
/// template or of a profile choice reaches the next video only) and stored with the video (<see cref="Videos.VideoOptions.Settings"/>), so a
/// new version is made the same. Readers take one of the narrow interfaces; the flat members below are those interfaces (not stored).
/// </summary>
public sealed class VideoSettings : IVideoSettings
{
    /// <summary>The template copy (identity and production).</summary>
    public VideoStyle Template { get; init; } = new();

    /// <summary>The profile's look copy.</summary>
    public VideoLook Look { get; init; } = new();

    /// <summary>The profile's music and reference copy.</summary>
    public VideoMedia Media { get; init; } = new();

    /// <summary>The style the model chose for this video (empty until it chose one).</summary>
    public RunLook Run { get; init; } = new();

    /// <inheritdoc />
    [JsonIgnore]
    public Guid TemplateId => Template.Id;

    /// <inheritdoc />
    [JsonIgnore]
    public bool Subtitles => Template.Identity.Subtitles;

    /// <inheritdoc />
    [JsonIgnore]
    public bool WordHighlight => Template.Identity.WordHighlight;

    /// <inheritdoc />
    [JsonIgnore]
    public bool ProgressBar => Template.Identity.ProgressBar;

    /// <inheritdoc />
    [JsonIgnore]
    public bool ReadableText => Template.Identity.ReadableText;

    /// <inheritdoc />
    [JsonIgnore]
    public string FontId => Template.Identity.FontId;

    /// <inheritdoc />
    [JsonIgnore]
    public FontEmphasis FontEmphasis => Template.Identity.FontEmphasis;

    /// <inheritdoc />
    [JsonIgnore]
    public TitleStyle TitleStyle => Template.Identity.TitleStyle;

    /// <inheritdoc />
    [JsonIgnore]
    public TitlePosition TitlePosition => Template.Identity.TitlePosition;

    /// <inheritdoc />
    [JsonIgnore]
    public string PaletteId => Template.Identity.PaletteId;

    /// <inheritdoc />
    [JsonIgnore]
    public VideoPalette? CustomPalette => Template.Identity.CustomPalette;

    /// <inheritdoc />
    [JsonIgnore]
    public string CustomPaletteName => Template.Identity.CustomPaletteName;

    /// <inheritdoc />
    [JsonIgnore]
    public ClosingPlacement Closing => Template.Identity.Closing;

    /// <inheritdoc />
    [JsonIgnore]
    public ClosingPhrase ClosingPhrase => Template.Identity.ClosingPhrase;

    /// <inheritdoc />
    [JsonIgnore]
    public ClosingPlatform ClosingPlatform => Template.Identity.ClosingPlatform;

    /// <inheritdoc />
    [JsonIgnore]
    public DrawStyle DrawStyle => Run.Preset ?? Look.DrawStyle;

    /// <inheritdoc />
    [JsonIgnore]
    public string ChosenStyle => Run.Words;

    /// <inheritdoc />
    [JsonIgnore]
    public MotionIntensity Motion => Look.Motion;

    /// <inheritdoc />
    [JsonIgnore]
    public bool Finish => Look.Finish;

    /// <inheritdoc />
    [JsonIgnore]
    public VideoMusic Music => Media.Music;

    /// <inheritdoc />
    [JsonIgnore]
    public References.ReferenceTempoProfile? Reference => Media.Reference;

    /// <inheritdoc />
    /// <remarks>A reference sets the narration tempo it suggests, as measuring it in the template did before 0.1.54.</remarks>
    [JsonIgnore]
    public Speech.NarrationTempo Tempo => Media.Reference is { } reference ? References.ReferenceTempoMapper.Suggest(reference).Tempo : Template.Production.Tempo;

    /// <inheritdoc />
    [JsonIgnore]
    public SceneDrawer Drawer => Template.Production.Drawer;

    /// <inheritdoc />
    [JsonIgnore]
    public QualityMode Quality => Template.Production.Quality;

    /// <inheritdoc />
    [JsonIgnore]
    public bool PlanReview => Template.Production.PlanReview;

    /// <inheritdoc />
    [JsonIgnore]
    public bool FirstSceneReview => Template.Production.FirstSceneReview;

    /// <summary>The same settings with the style the model chose for this video (the choices themselves do not change).</summary>
    public VideoSettings WithRun(RunLook run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return new VideoSettings { Template = Template, Look = Look, Media = Media, Run = run };
    }

    /// <summary>
    /// The settings of a video whose spoken closing cannot be spoken (no voice: narration off): the closing goes on screen instead
    /// (Voice → Screen, Both → Screen), so the video still ends with it. Any other settings are returned as they are.
    /// </summary>
    public VideoSettings WithoutVoice()
    {
        if (Template.Identity.Closing is not (ClosingPlacement.Voice or ClosingPlacement.Both))
        {
            return this;
        }

        var template = VideoStyleRules.Copy(Template);
        template.Identity.Closing = ClosingPlacement.Screen;
        return new VideoSettings { Template = template, Look = Look, Media = Media, Run = Run };
    }
}
