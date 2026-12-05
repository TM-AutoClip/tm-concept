using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Videos;

/// <summary>
/// Concept → video (plan §6.1): 0 the engine and ffmpeg must be installed (checked before anything is paid for) · A prepare (scenes, no
/// model; the placeholders of the concept text are read: pauses and speed for the voice, transitions for the scenes) · B narration per scene
/// with the profile's narration step (<see cref="SceneNarrator"/>, the same as a new version; cached; off = silent video with a warning, a
/// chosen voice that fails stops the video) · D images (the profile's images step: off = no image call at all, a failure stops the
/// video before the code call, and an engine that cannot run here at all (<see cref="IImageEngine.Problem"/>) stops it at A, before the paid
/// prompt call; the prompts are written by the video code model, one prompt per scene with its number is checked and repaired once (a cut-off answer keeps its complete prompts); generated
/// images and their prompts are kept per concept until the video is made, so a retry does not pay for them again) · C timing in C# after the
/// clips and images (a pause lengthens its scene) · E
/// video code from the model, safety check, one repair · F render (processor only), one repair with the error text · H mux into the work
/// folder, then the finished file is moved into the library's version folder (<see cref="VideoFolders"/>); subtitles (.srt always, burned
/// ASS when chosen), the narration text (always), the engine project as it rendered and the scene clips (for a later re-render) ·
/// I thumbnail, video and cost rows (with the concept's share of its generation run as a line of its own, outside the video's total),
/// concept marked produced. Every paid call is counted in the cost, also when it fails (a cut-off code answer is billed). A failed or
/// canceled run leaves nothing half-written in the library and removes its work files (a rejected code is kept there as text for
/// reading); what it paid is kept as a <see cref="RunKind.FailedVideo"/> run, so the month's spending counts it. The code, render, mux and
/// version steps are <see cref="VideoAssembler"/>'s, shared with the later versions (<see cref="VideoRemaker"/>). The progress names every step
/// of the plan, the scenes done, the code call's tokens and what was paid so far (<see cref="VideoStepProgress"/>, the one list of the costs).
/// S5 of the code layout report (B19, 29 Nov 2026): each step is its own class (<see cref="IVideoStep"/>, from DI, run by its order on one
/// <see cref="VideoRun"/>); this class reads the profile's choices, builds the run's plan from the steps' rows and guards the run.
/// </summary>
public sealed class VideoPipeline(IEnumerable<IVideoEngine> engines, IEnumerable<IVideoStep> steps, IStepModelResolver resolver, IVideoAssembler assembler,
    IAppPaths paths, IGpuCoordinator gpu, TimeProvider clock, IVideoWorkLayout layout, ILogger<VideoPipeline> logger,
    IQualityRules qualityRules, Profiles.IChoiceScopes scopes, Covers.ICoverSwitch cover) : IVideoPipeline
{
    /// <summary>Work folders of runs older than this are removed by <see cref="CleanWork"/>.</summary>
    public static readonly TimeSpan WorkKeep = TimeSpan.FromDays(7);

    // The steps in the order of the work (S5, B19: from DI, each with its own rows and weights; before, a static list here).
    private readonly IReadOnlyList<IVideoStep> _steps = steps.OrderBy(s => s.Order).ToList();

    /// <summary>Makes the video.</summary>
    public async Task<VideoRecord> RunAsync(VideoJob job, IProgress<VideoProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var watch = Stopwatch.StartNew();
        var profile = job.Profile;
        var options = job.Options;
        var engine = engines.FirstOrDefault(e => e.Kind == options.Engine) ?? throw new VideoException($"Engine {options.Engine} is not available.") { Code = "render" };

        // 0. Nothing is paid for before the engine can render: a missing Node / ffmpeg / package / browser used to show up only after the
        // narration, images and code were bought.
        var status = engine.Status();
        if (!status.Ready)
        {
            logger.LogWarning("Video not started: {Engine} is not installed (missing: {Missing})", engine.Name, string.Join(", ", status.Missing));
            throw new VideoException($"{engine.Name} is not installed (missing: {string.Join(", ", status.Missing)}).") { Code = "missing" };
        }

        var id = Guid.NewGuid();

        // The profile's narration and image choices of the video's own direction (its choices on the video page; plan 0.1.92: a mixed night
        // queue makes each video with its direction's models). Off = no voice / no image call at all, a warning at
        // most. A chosen model that cannot be made ready is an unexpected failure and stops the video (the developer's rule of 16 Nov 2026:
        // 0.1.15 went on without images when sd-cli could not start, and the user paid for a code call of a video he did not want).
        var scope = scopes.Of(new JobShapeSource(profile, job.Concept));
        var speechChoice = options.Speech ? await resolver.ChoiceAsync(PipelineSteps.Speech, scope, cancellationToken).ConfigureAwait(false) : null;
        var imageChoice = options.Images == ImageSources.Model ? await resolver.ChoiceAsync(PipelineSteps.Images, scope, cancellationToken).ConfigureAwait(false) : null;

        // F11 (0.1.50): the quality check step's model, only when the template's quality mode reviews (Fast: not even read).
        var reviewerChoice = qualityRules.Reviews(options.Settings)
            ? await resolver.ChoiceAsync(PipelineSteps.QualityCheck, scope, cancellationToken).ConfigureAwait(false)
            : null;
        // Plan 0.1.93: the cover's text and image models of the video's direction (no default: none chosen = no cover). Plan 0.1.94: only
        // when "Kapak da üret" is on as this video starts (read once here: a change while the queue runs reaches the next video).
        var covered = cover.On;
        var choices = new VideoStepChoices(speechChoice, imageChoice, reviewerChoice)
        {
            CoverText = covered ? await resolver.ChoiceAsync(PipelineSteps.CoverText, scope, cancellationToken).ConfigureAwait(false) : null,
            CoverImage = covered ? await resolver.ChoiceAsync(PipelineSteps.CoverImage, scope, cancellationToken).ConfigureAwait(false) : null,
        };
        logger.LogInformation("Video {Id} started: concept {Concept}, {Engine}, code model {Provider}/{Model}, voice {Voice}, images {Images}", id, job.Concept.Id,
            engine.Name, job.CodeModel.Model.Provider, job.CodeModel.Model.Id, choices.SpeechOn ? speechChoice!.Provider + "/" + speechChoice.Model : "off",
            choices.ImagesOn ? imageChoice!.Provider + "/" + imageChoice.Model : "off");
        var work = assembler.WorkFolder(id);

        // The run's plan: the rows of every step it does, in the order of the work (the timing needs the clips and the images, so it comes
        // after both).
        var plan = new VideoStepProgress(_steps.SelectMany(s => s.Rows(choices)).ToList(), progress);
        var run = new VideoRun(job, engine, id, work, choices, plan, watch);

        try
        {
            return await assembler.GuardAsync(profile.Id, job.CodeModel, work, run.Target, plan, watch, () => MakeAsync(run, cancellationToken)).ConfigureAwait(false);
        }
        catch (VideoException ex) when (run.Warnings.Count > 0)
        {
            // The warnings gathered before the failure are still shown with it (narration off…).
            throw new VideoException(ex.Message, ex.InnerException ?? ex) { Code = ex.Code, SpentUsd = ex.SpentUsd, Warnings = [.. run.Warnings] };
        }
    }

    private async Task<VideoRecord> MakeAsync(VideoRun run, CancellationToken cancellationToken)
    {
        foreach (var step in _steps)
        {
            await step.RunAsync(run, cancellationToken).ConfigureAwait(false);
        }

        return run.Record ?? throw new InvalidOperationException("The video steps ended without a record.");
    }

    /// <summary>
    /// The end of the video queue: the local model still on the graphics card (a language model, an image model, a voice) is unloaded, so the
    /// card is free again for the user's own programs; nothing when another page uses it. A failure is only logged by the coordinator.
    /// </summary>
    public Task FreeCardAsync(CancellationToken cancellationToken) => gpu.FreeAsync(cancellationToken);

    /// <summary>
    /// Called once at start, before any video runs (no run can own a work folder then). A run's work folder left by an app that was closed
    /// or killed mid-run is an orphan: it is emptied at once, except a rejected code kept for reading (the folder goes with it after
    /// <see cref="WorkKeep"/>). Scene images that were paid for stay for a retry until <see cref="WorkKeep"/>. 0.1.28: also what
    /// <see cref="CleanOld"/> takes, and the listen and sample-render files (nothing plays or renders them at start). 1 Dec 2026 (plan
    /// "gelistirici-todo-concept-plani" L2, L5): whisper.cpp's work folders a hearing could not delete and the Python children's temporary
    /// folder (nothing hears or runs Python at start).
    /// </summary>
    public void CleanWork()
    {
        var runs = layout.RunsRoot;
        if (Directory.Exists(runs))
        {
            foreach (var folder in Directory.EnumerateDirectories(runs).Where(f => clock.GetUtcNow() - Directory.GetLastWriteTimeUtc(f) <= WorkKeep))
            {
                assembler.CleanFailed(folder, new VersionTarget());
            }
        }

        CleanOld();
        assembler.TryDelete(layout.ListenFolder);
        assembler.TryDelete(layout.SampleFolder);
        assembler.TryDelete(Path.Combine(paths.WorkDirectory, WorkFolders.Whisper));
        assembler.TryDelete(Path.Combine(paths.WorkDirectory, WorkFolders.ChildTemp));

        // Plan L1 (1 Dec 2026): an Openverse download the app was closed or killed in the middle of leaves its ".part" file in the picked
        // music folder (a finished or failed download deletes its own); nothing downloads at start.
        DeleteOlder(Path.Combine(paths.DataDirectory, Music.OpenverseRules.Folder), DateTimeOffset.MaxValue, "*" + Music.OpenverseRules.PartExtension);

        // 0.1.52 (S1): a reference measure's folder left by a closed or killed app (with a downloaded video in it); nothing measures at start.
        assembler.TryDelete(Path.Combine(paths.WorkDirectory, References.ReferenceLimits.Folder));
    }

    /// <summary>
    /// At start and at the end of the video queue (0.1.28; until then only at start, and the cached narration never): what is older than its
    /// keep time and so no retry uses: run folders, scene images and cached narration older than <see cref="WorkKeep"/>, and voice sample
    /// work files older than a day (a crash left them; a request deletes its own right after it). A file that cannot be removed now is
    /// logged and tried again next time (the storage page lists it meanwhile).
    /// </summary>
    public void CleanOld()
    {
        var now = clock.GetUtcNow();
        foreach (var root in new[] { layout.RunsRoot, layout.SceneImagesRoot })
        {
            if (Directory.Exists(root))
            {
                foreach (var folder in Directory.EnumerateDirectories(root).Where(f => now - Directory.GetLastWriteTimeUtc(f) > WorkKeep))
                {
                    assembler.TryDelete(folder);
                }
            }
        }

        DeleteOlder(layout.SpeechCacheFolder, now - WorkKeep);
        DeleteOlder(layout.VoicesFolder, now - TimeSpan.FromDays(1));
    }

    /// <summary>
    /// Deletes the files of <paramref name="folder"/> (those matching <paramref name="pattern"/>, all by default) last written before
    /// <paramref name="before"/>.
    /// </summary>
    private void DeleteOlder(string folder, DateTimeOffset before, string pattern = "*")
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(folder, pattern).Where(f => File.GetLastWriteTimeUtc(f) < before.UtcDateTime))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "An old work file could not be removed yet");
            }
        }
    }
}
