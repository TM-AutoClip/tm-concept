namespace TMConcept.Core.Styles;

/// <summary>
/// How a template's videos are produced (S1, 28 Nov 2026, B1 of the code layout report; the other part of <see cref="VideoStyle"/>): who
/// draws, the narration tempo, the quality mode and the plan reviews. Saved in the template's JSON and copied into a video's frozen settings
/// (<see cref="VideoSettings"/>); readers take <see cref="IProductionSettings"/> (the tempo in effect, which a reference video can change,
/// through <see cref="ITempoSettings"/>).
/// </summary>
public sealed class ProductionSettings : IProductionSettings
{
    /// <summary>
    /// Who draws the HyperFrames videos (0.1.33, <see cref="SceneDrawer"/>): the app from the model's scene plan, or the model's own code. A
    /// template saved before has none in its JSON and keeps the model's code; the editor starts a new template with the app's drawer.
    /// </summary>
    public SceneDrawer Drawer { get; set; } = SceneDrawer.FreeCode;

    /// <summary>
    /// The narration's breathing room (0.1.31): the silence after every sentence and between scenes (<see cref="Speech.ITempoProfile.Pacing"/>). A
    /// template saved before has none in its JSON and reads as the default. With a reference video the video uses the tempo it suggests (<see cref="Speech.ITempoCatalog.Of(ITempoSettings)"/>).
    /// </summary>
    public Speech.NarrationTempo Tempo { get; set; } = Speech.ITempoCatalog.DefaultTempo;

    /// <summary>
    /// "Show the plan and wait for approval" (F10, 0.1.49; the app's drawer only, <see cref="Plans.PlanDrawer.Draws"/>): after the scene plan the
    /// video waits on the video page with a sheet of still frames of the plan (placeholders instead of the scene images, nothing paid for
    /// them yet); approve, or notes per scene for one new plan call, or reject (the images are never paid for). Ignored in night mode. Off by
    /// default and in a template saved before (its JSON has none), so its videos are made as they were.
    /// </summary>
    public bool PlanReview { get; set; }

    /// <summary>
    /// "One scene first" (F10, 0.1.49; only with <see cref="PlanReview"/>): after the plan is approved the first scene's image is made and the
    /// scene drawn, shown, and the video waits once more before the other images. No call more, only the order. Off by default.
    /// </summary>
    public bool FirstSceneReview { get; set; }

    /// <summary>
    /// The quality mode (F11, 0.1.50, <see cref="QualityMode"/>): Fast (the default, and what a template saved before reads as) makes the video
    /// as before; Standard reviews the rendered frames and scores the video (a report only); Careful also repairs in rounds. The reviewer is the
    /// video page's "quality check" step; its calls are in the estimate.
    /// </summary>
    public QualityMode Quality { get; set; } = QualityMode.Fast;
}
