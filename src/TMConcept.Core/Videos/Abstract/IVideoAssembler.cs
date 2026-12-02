using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Engines;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Render;
using TMConcept.Core.Runs;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;
using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>Writes, renders, keeps and cleans a video's versions: the shared work of the video, remake and fix paths (code layout: callers depend on this contract).</summary>
public interface IVideoAssembler
{
    /// <summary>The background music step (0.1.44 C3, 0.1.45 C4 + F7 + F8).</summary>
    IVideoMusicStep Music { get; }

    /// <summary>The work folder of a run.</summary>
    string WorkFolder(Guid id);

    /// <summary>
    /// E + F: the video code from <paramref name="codeModel"/> for <paramref name="input"/> (paid; every call is spent in
    /// <paramref name="steps"/>, also a cut-off one; the call's phase and tokens are reported while it streams), written into
    /// <c>&lt;work&gt;/project</c> after the safety check (a rejected code gets one repair), then the render (a failed render gets one repair with
    /// its error text, unless the code was repaired already). Without subtitles (<see cref="IStyleResolver.SubtitlesOn"/>) the prompt and the
    /// engine get the input without captions (<see cref="RenderInputBuilder.ForEngine"/>), so the code cannot draw the narration. With a
    /// template (<see cref="VideoOptions.Settings"/>) the input gets its tokens (<see cref="RenderStyleBuilder"/>), the prompt its block, the project
    /// its font, and the code the template check after the safety check (<see cref="VideoStyleCheck"/>: a finding takes the same single repair;
    /// colours outside the palette are replaced without one). With scene images the code must show them (<see cref="ImageUseCheck"/>, a finding
    /// like the others). 20 Nov 2026: a model on this computer gets no repair after a failed check: the app's own animation is rendered at
    /// once (<see cref="IVideoEngine.FallbackCode"/>, until then only after a second failure). After the render one frame from the middle of
    /// every scene is checked (<see cref="FrameCheck"/>): a near-empty frame, or one that does not show its scene image, makes a local model's
    /// video render again with the app's own animation (<see cref="RenderOutcome.FrameFallback"/>). An online model's video stops with the
    /// reason ("frames"; no paid repair, the developer's decision) only when most of its scenes fail (<see cref="FrameCheckLimits.StopShare"/>;
    /// the 0.1.30 review: one title card or one split layout must not throw away a paid video while the limits are not tuned on real online
    /// renders); fewer failing scenes keep the video with a warning (<see cref="RenderOutcome.FrameWeak"/>), as does the app's own animation
    /// when it fails the check. A local model's code that fails to render gets its free repair, and when that fails too the app's own animation
    /// is rendered (the decision that a local model falls back to it). 0.1.33: a HyperFrames video whose template chooses the app's drawer
    /// (<see cref="Plans.PlanDrawer.Draws"/>) gets a scene plan from the same model instead of code (<see cref="DrawAsync"/>).
    /// </summary>
    Task<RenderOutcome> CodeAndRenderAsync(IVideoEngine engine, ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id, IVideoStepProgress steps, CancellationToken cancellationToken, PlanContext? plan = null);

    /// <summary>
    /// F10 (0.1.49): the scene plan of a video whose template shows it before the images: the template's tokens and font go into the input and
    /// the project (as for <see cref="DrawAsync"/>), then the plan call (paid, spent in <paramref name="steps"/>) without image points (the
    /// pictures are placeholders yet); with <paramref name="notes"/> it is planned again from <paramref name="previous"/> and the notes in one
    /// call. Sets every scene's plan; returns the answer the plan was read from.
    /// </summary>
    Task<string> DraftPlanAsync(ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id, IVideoStepProgress steps, PlanContext context, IReadOnlyList<SceneNote>? notes, string previous, CancellationToken cancellationToken);

    /// <summary>
    /// F10 (0.1.49): the still frames of the planned <paramref name="input"/>: the app's drawer renders a small, slow copy
    /// (<see cref="PlanReviewRules.PreviewInput"/>; only the first <paramref name="scenes"/> scenes when given) from a copy of the project
    /// (the placeholders, or the first scene's real image) in <c>&lt;work&gt;/preview/&lt;name&gt;</c>, and ffmpeg lays the key moments of its
    /// beats out as one sheet. Processor only, nothing paid. Returns the sheet's file, or empty when the render or the sheet failed (logged; the
    /// preview then lists the scenes without it, the video is not stopped for a preview).
    /// </summary>
    Task<string> PreviewAsync(IVideoEngine engine, VideoOptions options, RenderInput input, string work, string name, int scenes, CancellationToken cancellationToken);

    /// <summary>
    /// F without a model: the kept <paramref name="code"/> is written with the new <paramref name="input"/> into <c>&lt;work&gt;/project</c>
    /// (whatever is already there, the scene images, stays) and rendered once. A failure is not repaired: a repair would be a paid call.
    /// Without subtitles the engine gets the input without captions, as at the first make; the video's template snapshot (when it has one) gives
    /// the input its tokens and the project its font again. The kept code already passed the template check when it was made.
    /// </summary>
    Task<RenderOutcome> RenderKeptAsync(IVideoEngine engine, string code, VideoOptions options, RenderInput input, string work, IVideoStepProgress steps, CancellationToken cancellationToken);

    /// <summary>
    /// H + I: subtitles from the input's captions, timed by the spoken parts around the pauses (<see cref="SubtitleSources"/>; burned in when chosen), the clips joined with the silent video into the work folder (with a
    /// fade through black at the start of each scene with a soft transition, see <see cref="Fades"/>), then
    /// the version folder gets only finished files — subtitles, the narration text, the engine project as it rendered and the clips, the
    /// video, the motion check's frame strips (0.1.41, <see cref="MotionAsync"/>), the thumbnail — and the record with its cost lines and
    /// warnings is saved.
    /// </summary>
    Task<VideoRecord> SaveAsync(VersionSave save, IVideoStepProgress steps, CancellationToken cancellationToken);

    /// <summary>
    /// The template's background music for a run, checked before anything is paid for (<see cref="VideoMusicStep.PrepareAsync"/>): off =
    /// <c>null</c>; a missing or unreadable file, or a library that is not installed, stops the video with <c>music</c> (rule 17).
    /// </summary>
    Task<PreparedMusic?> PrepareMusicAsync(IMusicSettings? style, string? keptVersion, string work, CancellationToken cancellationToken);

    /// <summary>
    /// Runs the body of a video run with the failure handling every run shares: a failure or a cancel removes what the run wrote
    /// (<see cref="CleanFailed"/>), keeps what it paid (<paramref name="steps"/>' costs) as a run (<see cref="KeepLostAsync"/>, under
    /// <paramref name="payer"/>'s provider) and goes up as a <see cref="VideoException"/> with its code and what was spent (a cancel goes up as
    /// it is).
    /// </summary>
    Task<VideoRecord> GuardAsync(Guid profileId, ResolvedModel? payer, string work, VersionTarget target, IVideoStepProgress steps, System.Diagnostics.Stopwatch watch, Func<Task<VideoRecord>> body);

    /// <summary>
    /// Keeps what a failed or canceled run paid as a run of its own (nothing when it paid nothing). A failure to write it is logged and
    /// does not hide the run's own failure.
    /// </summary>
    Task KeepLostAsync(Guid profileId, ResolvedModel? model, IReadOnlyList<VideoCost> spent, string code, RunStatus status, TimeSpan elapsed);

    /// <summary>
    /// After a failure or a cancel: the library keeps nothing of this run (the version folder it created is removed, and the concept's folder
    /// when nothing else is in it; in an existing folder only what it wrote), and the work folder is emptied except a rejected code, which
    /// stays for reading until the start-up clean-up.
    /// </summary>
    void CleanFailed(string work, VersionTarget target);

    /// <summary>Removes a folder; a file still held (a process that was just killed) is logged and left for the start-up clean-up.</summary>
    void TryDelete(string folder);
}
