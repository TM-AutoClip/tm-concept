using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Render;
using TMConcept.Core.Runs;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The steps every video run shares — the first make (<see cref="VideoPipeline"/>) and each later version (<see cref="VideoRemaker"/>): the
/// video code from the model with its safety check and one repair, the render with one repair; a render of kept code without any model;
/// the mux and the version folder with its record; and after a failure the clean-up and keeping what was paid as a run. Moved here from
/// the pipeline unchanged, so a version is made exactly as the first video was.
/// </summary>
/// <remarks>
/// 0.1.88 (big classes 3): this class only hands the work to its parts, each bound to an interface and made by the container: the code and
/// render of a model's code (<see cref="ICodeRenderer"/>), a video drawn by the app (<see cref="IDrawnRenderer"/>), kept code
/// (<see cref="IKeptCodeRenderer"/>), the version folder (<see cref="IVersionSaver"/> with its <see cref="IAssemblyStep"/>s), the failure
/// handling (<see cref="IRunGuard"/>) and the run's folders (<see cref="IRunFolders"/>). Until then it held all of them (1301 lines, 8 public
/// statics).
/// </remarks>
public sealed class VideoAssembler(ICodeRenderer code, IDrawnRenderer drawn, IKeptCodeRenderer kept, IVersionSaver saver, IRunGuard guard,
    IRunFolders folders, IVideoMusicStep musicStep, IVideoWorkLayout layout, Plans.IPlanDrawer drawer) : IVideoAssembler
{
    /// <summary>The background music step (0.1.44 C3, 0.1.45 C4 + F7 + F8).</summary>
    public IVideoMusicStep Music => musicStep;

    /// <summary>The work folder of a run.</summary>
    public string WorkFolder(Guid id) => layout.RunFolder(id);

    /// <summary>
    /// E + F: the video code from <paramref name="codeModel"/>, written, checked and rendered (<see cref="ICodeRenderer"/>); 0.1.33: a
    /// HyperFrames video whose template chooses the app's drawer (<see cref="Plans.IPlanDrawer.Draws"/>) gets a scene plan from the same model
    /// instead of code (<see cref="IDrawnRenderer.DrawAsync"/>).
    /// </summary>
    public async Task<RenderOutcome> CodeAndRenderAsync(IVideoEngine engine, ResolvedModel codeModel, VideoOptions options, RenderInput input, string work,
        Guid id, IVideoStepProgress steps, CancellationToken cancellationToken, PlanContext? plan = null)
    {
        ArgumentNullException.ThrowIfNull(engine);
        return drawer.Draws(engine.Dialect, options?.Settings)
            ? await drawn.DrawAsync(engine, codeModel, options!, input, work, id, steps, plan ?? new PlanContext(), cancellationToken).ConfigureAwait(false)
            : await code.RenderAsync(engine, codeModel, options!, input, work, id, steps, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>F10 (0.1.49): the scene plan of a video whose template shows it before the images (<see cref="IDrawnRenderer.DraftPlanAsync"/>).</summary>
    public Task<string> DraftPlanAsync(ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id,
        IVideoStepProgress steps, PlanContext context, IReadOnlyList<SceneNote>? notes, string previous, CancellationToken cancellationToken) =>
        drawn.DraftPlanAsync(codeModel, options, input, work, id, steps, context, notes, previous, cancellationToken);

    /// <summary>F10 (0.1.49): the still frames of the planned input (<see cref="IDrawnRenderer.PreviewAsync"/>).</summary>
    public Task<string> PreviewAsync(IVideoEngine engine, VideoOptions options, RenderInput input, string work, string name, int scenes,
        CancellationToken cancellationToken) =>
        drawn.PreviewAsync(engine, options, input, work, name, scenes, cancellationToken);

    /// <summary>F without a model: the kept code rendered once with the new input (<see cref="IKeptCodeRenderer"/>).</summary>
    public Task<RenderOutcome> RenderKeptAsync(IVideoEngine engine, string code, VideoOptions options, RenderInput input, string work,
        IVideoStepProgress steps, CancellationToken cancellationToken) =>
        kept.RenderAsync(engine, code, options, input, work, steps, cancellationToken);

    /// <summary>H + I: the mux, the version folder and its record (<see cref="IVersionSaver"/>).</summary>
    public Task<VideoRecord> SaveAsync(VersionSave save, IVideoStepProgress steps, CancellationToken cancellationToken) =>
        saver.SaveAsync(save, steps, cancellationToken);

    /// <summary>
    /// The template's background music for a run, checked before anything is paid for (<see cref="VideoMusicStep.PrepareAsync"/>): off =
    /// <c>null</c>; a missing or unreadable file, or a library that is not installed, stops the video with <c>music</c> (rule 17).
    /// </summary>
    public Task<PreparedMusic?> PrepareMusicAsync(IMusicSettings? style, string? keptVersion, string work, CancellationToken cancellationToken) =>
        musicStep.PrepareAsync(style, keptVersion, work, cancellationToken);

    /// <summary>Runs the body of a video run with the failure handling every run shares (<see cref="IRunGuard.GuardAsync"/>).</summary>
    public Task<VideoRecord> GuardAsync(Guid profileId, ResolvedModel? payer, string work, VersionTarget target, IVideoStepProgress steps,
        System.Diagnostics.Stopwatch watch, Func<Task<VideoRecord>> body) =>
        guard.GuardAsync(profileId, payer, work, target, steps, watch, body);

    /// <summary>Keeps what a failed or canceled run paid as a run of its own (<see cref="IRunGuard.KeepLostAsync"/>).</summary>
    public Task KeepLostAsync(Guid profileId, ResolvedModel? model, IReadOnlyList<VideoCost> spent, string code, RunStatus status, TimeSpan elapsed) =>
        guard.KeepLostAsync(profileId, model, spent, code, status, elapsed);

    /// <summary>After a failure or a cancel: the library keeps nothing of this run (<see cref="IRunFolders.CleanFailed"/>).</summary>
    public void CleanFailed(string work, VersionTarget target) => folders.CleanFailed(work, target);

    /// <summary>Removes a folder; a file still held is logged and left for the start-up clean-up.</summary>
    public void TryDelete(string folder) => folders.TryDelete(folder);
}
