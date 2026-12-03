using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Chat;

namespace TMConcept.Core.Videos;

/// <summary>
/// A video drawn by the app's scene drawer (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>). The scene plan
/// (<see cref="Plans.ScenePlanner"/>: the code model writes each scene's base, points and beats; the image points model places them; the beats
/// follow the spoken sentences), then the app's drawer (<see cref="Plans.IPlanDrawer.Code"/>) is written without the code check (no model
/// wrote it) and rendered. A render that fails falls back to the app's simple animation; scenes that fail the frame check keep the video with
/// a warning (no paid repair for an app file).
/// </summary>
public sealed class DrawnRenderer(IStyleResolver styles, IRenderStyleBuilder renderStyle, Plans.IScenePlanner planner, Plans.IPlanDrawer drawer,
    IVideoMusicStep musicStep, IPlanSheet sheets, IVideoWorkLayout layout, IRenderRequests requests, IVideoCodeWriter writer, IAppAnimation animation,
    IFrameFindings frames, ITextBoost boost, IRunFolders folders, ILogger<DrawnRenderer> logger) : IDrawnRenderer
{
    /// <inheritdoc />
    public async Task<RenderOutcome> DrawAsync(IVideoEngine engine, ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id,
        IVideoStepProgress steps, PlanContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(codeModel);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(context);
        var style = options.Settings;
        renderStyle.Apply(input, style);
        await boost.BoostAsync(input, work, cancellationToken).ConfigureAwait(false);
        var project = layout.Project(work);
        writer.PlaceFonts(project, style, input.Language);
        steps.Report(VideoStepKind.Code, 0.1);
        var planRequest = new Plans.PlanRequest(codeModel, context.PointsModel, input, style, context.Spans, context.ImagePrompts, project, id,
            context.Music?.Guide, styles.SubtitlesOn(options), MusicHints: context.Music is { Automatic: true }, ContentKind: context.ContentKind,
            TargetSeconds: context.TargetSeconds);
        if (context.Planned)
        {
            // F10 (0.1.49): the plan was made and approved before the images; only its image points are placed now that they are there.
            await planner.PlaceAsync(planRequest, steps, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await planner.PlanAsync(planRequest, steps, cancellationToken).ConfigureAwait(false);
        }

        // 0.1.45: a library track chosen by the concept follows the plan's music hints; the scene changes move onto its beats before the render.
        // 0.1.46: generated music is made here from the same hints (after the narration), its price spent as the "music" line.
        var chosen = context.Music is { Automatic: true }
            ? await musicStep.SettleAsync(context.Music, style, input, context.Clips, work, align: true, cancellationToken, VideoMusicStep.Spender(steps, id),
                steps.MusicReporter, videoId: id)
                .ConfigureAwait(false)
            : null;
        steps.Finish(VideoStepKind.Code);
        var request = requests.Create(project, drawer.Code, RenderInputBuilder.ForEngine(input, styles.SubtitlesOn(options)), layout.SilentVideo(work));
        var engineProgress = new ForwardProgress<EngineEvent>(e => steps.Report(VideoStepKind.Render, e.Ratio ?? 0, e.Message));
        var appCode = false;
        var finish = input.Style?.Finish;
        var renderWatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            engine.WriteProject(request);
            await engine.RenderAsync(request, engineProgress, cancellationToken).ConfigureAwait(false);

            // F12 (0.1.43): the render time next to the finishing layer, so its cost shows in the log (the same video with it off is the measure).
            logger.LogInformation("The app's drawer rendered in {Seconds:0.0} s ({PerSecond:0.00} s per video second); finishing layer {Finish}",
                renderWatch.Elapsed.TotalSeconds, renderWatch.Elapsed.TotalSeconds / Math.Max(1, input.DurationSeconds),
                finish is null ? "off" : string.Join("+", FinishNames(finish)));
        }
        catch (EngineException ex) when (ex.Code is "render" or "check")
        {
            logger.LogWarning("The app's scene drawer did not render ({Error}); the app's simple animation is used", ex.Message);
            request = animation.Write(engine, request, style) ?? throw new VideoException("Render failed: " + ex.Message, ex) { Code = "render" };
            await animation.RenderAsync(engine, request, engineProgress, cancellationToken).ConfigureAwait(false);
            appCode = true;
        }
        catch (EngineException ex)
        {
            throw new VideoException("Render failed: " + ex.Message, ex) { Code = "render" };
        }

        var (findings, _) = await frames.FindAsync(request, cancellationToken).ConfigureAwait(false);
        if (findings.Count > 0)
        {
            logger.LogWarning(Activity.LogEvents.OnScreen, "The drawn video does not show {Failed} scenes well ({Findings}); it is kept with a warning",
                findings.Count, string.Join(" · ", findings));
        }

        steps.Finish(VideoStepKind.Render);
        return new RenderOutcome(request, false, input) { AppCode = appCode, FrameWeak = findings.Count > 0, Music = chosen };
    }

    /// <inheritdoc />
    /// <remarks>
    /// F10 (0.1.49): the template's tokens and font go into the input and the project (as for <see cref="DrawAsync"/>), then the plan call
    /// (paid, spent in the steps) without image points (the pictures are placeholders yet); with notes it is planned again from the previous
    /// answer and the notes in one call. Sets every scene's plan.
    /// </remarks>
    public async Task<string> DraftPlanAsync(ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id,
        IVideoStepProgress steps, PlanContext context, IReadOnlyList<SceneNote>? notes, string previous, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(steps);
        var style = options.Settings;
        renderStyle.Apply(input, style);
        var project = layout.Project(work);
        writer.PlaceFonts(project, style, input.Language);
        steps.Report(VideoStepKind.Code, 0.1);
        var (_, answer) = await planner.DraftAsync(new Plans.PlanRequest(codeModel, null, input, style, context.Spans, context.ImagePrompts, project, id,
            context.Music?.Guide, styles.SubtitlesOn(options), MusicHints: context.Music is { Automatic: true }, Notes: notes, Previous: previous,
            ContentKind: context.ContentKind, TargetSeconds: context.TargetSeconds), steps,
            cancellationToken).ConfigureAwait(false);
        return answer;
    }

    /// <inheritdoc />
    /// <remarks>
    /// F10 (0.1.49): the app's drawer renders a small, slow copy (<see cref="PlanReviewRules.PreviewInput"/>; only the first scenes when given)
    /// from a copy of the project (the placeholders, or the first scene's real image) in <c>&lt;work&gt;/preview/&lt;name&gt;</c>, and ffmpeg
    /// lays the key moments of its beats out as one sheet. Processor only, nothing paid. A failure is logged (the preview then lists the scenes
    /// without it, the video is not stopped for a preview).
    /// </remarks>
    public async Task<string> PreviewAsync(IVideoEngine engine, VideoOptions options, RenderInput input, string work, string name, int scenes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        var folder = layout.Preview(work, name);
        folders.TryDelete(folder);
        var project = layout.Project(folder);
        try
        {
            folders.CopyProject(layout.Project(work), project);
            var small = PlanReviewRules.PreviewInput(input, scenes);
            var video = Path.Combine(folder, "preview.mp4");
            var request = requests.Create(project, drawer.Code, RenderInputBuilder.ForEngine(small, styles.SubtitlesOn(options)), video);
            engine.WriteProject(request);
            await engine.RenderAsync(request, null, cancellationToken).ConfigureAwait(false);
            var moments = PlanReviewRules.KeyMoments(small);
            var columns = small.Width > small.Height ? PlanPreviewLimits.ColumnsLandscape : PlanPreviewLimits.ColumnsPortrait;
            var sheet = Path.Combine(folder, "sheet.png");
            if (await sheets.SheetAsync(video, moments, columns, sheet, cancellationToken).ConfigureAwait(false) && File.Exists(sheet))
            {
                logger.LogInformation("Plan preview {Name}: {Frames} still frames of {Scenes} scenes", name, moments.Count, small.Scenes.Count);
                return sheet;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            logger.LogWarning("The plan preview {Name} could not be drawn ({Error}); the scenes are listed without it", name, ex.Message);
        }

        return string.Empty;
    }

    /// <summary>The effects of a finishing layer that are on (for the log).</summary>
    private static IEnumerable<string> FinishNames(RenderFinish finish) =>
        new StyleFinish(finish.Tooth, finish.Grain, finish.Vignette, finish.Bloom, finish.Shadow, finish.Boil).Effects;
}
