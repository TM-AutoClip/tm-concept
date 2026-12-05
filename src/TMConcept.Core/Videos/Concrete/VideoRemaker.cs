using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Markers;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>
/// New versions of a made video (KURALLAR 12): every one is a new version folder next to the old ones (v2/, v3/…) with its own record;
/// older versions are never changed.
/// <list type="bullet">
/// <item><see cref="RevoiceAsync"/>: the narration text edited per scene (placeholders: pauses become silence, speed markers change the
/// voice's speed, a transition placeholder sets how the scene begins) and a voice chosen; the voice is made again on this computer (an online
/// voice is paid, nothing else; <see cref="SceneNarrator"/>, the same as the first video), each scene lasts as long as its new clip (a silent
/// one as long as its text takes to say, pauses included), <c>input.json</c> gets the new timing, texts and transitions, and the SAME kept
/// code is rendered again — no model call. The subtitles follow the new text; a fade is added by ffmpeg at the mux.</item>
/// <item><see cref="RecodeAsync"/>: another engine (HyperFrames ↔ Remotion ↔ Revideo) needs its own code: the code model writes it for the
/// same input (paid, with the usual one repair), and the kept scene images, clips and texts are used again.</item>
/// </list>
/// </summary>
public sealed class VideoRemaker(IEnumerable<IVideoEngine> engines, ISceneNarrator narrator, IVideoAssembler assembler, IAppPaths paths,
    Styles.IStyleResolver styles, Styles.IVideoSettingsProvider settings, IVersionTrimmer trimmer, IVersionFolders folders, IVideoWorkLayout layout, ILogger<VideoRemaker> logger,
    IRunFolders runFolders, Speech.IWaveFile waves, IJobShape shape, Frames.IFrameShapeCatalog frames, Concepts.IConceptStore concepts)
    : IVideoRemaker
{
    private static readonly (VideoStepKind Step, double Weight)[] RevoiceWeights =
        [(VideoStepKind.Prepare, 2), (VideoStepKind.Speech, 30), (VideoStepKind.Timing, 1), (VideoStepKind.Render, 55), (VideoStepKind.Mux, 10), (VideoStepKind.Save, 2)];

    private static readonly (VideoStepKind Step, double Weight)[] RecodeWeights =
        [(VideoStepKind.Prepare, 2), (VideoStepKind.Code, 25), (VideoStepKind.Render, 60), (VideoStepKind.Mux, 10), (VideoStepKind.Save, 3)];

    /// <summary>
    /// What a new version starts from: the version's folder, its engine (from its settings), the kept code and <c>input.json</c>. A version
    /// without them (made before 0.1.7 kept them, or files removed from outside) cannot be made again: <see cref="VideoException"/> "source";
    /// one kept as video only (0.1.76, <see cref="IVersionTrimmer"/>): <see cref="VideoFolders.VideoOnlyCode"/>.
    /// </summary>
    public VersionSource Load(VideoRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var folder = LibraryPaths.Resolve(paths.LibraryDirectory, record.Folder);

        // 0.1.76 (plan L4): a version the user kept as video only has no project, clips or music any more; the reason is said, not "no source".
        if (trimmer.IsVideoOnly(folder))
        {
            throw new VideoException("The version was kept as video only; it cannot be made again or fixed.") { Code = VideoFolders.VideoOnlyCode };
        }

        var options = settings.ForVersion(record);
        var engine = engines.FirstOrDefault(e => e.Kind == options.Engine)
            ?? throw new VideoException($"Engine {options.Engine} is not available.") { Code = "source" };
        var project = Path.Combine(folder, VideoFolders.Source);
        var inputFile = Path.Combine(project, VideoFolders.InputFile);
        var codeFile = Path.Combine(project, engine.CodeFile);
        if (!File.Exists(inputFile) || !File.Exists(codeFile))
        {
            throw new VideoException("The version has no kept project (source/input.json and the code file).") { Code = "source" };
        }

        var input = RenderInputBuilder.FromJson(File.ReadAllText(inputFile))
            ?? throw new VideoException("The kept input.json of the version cannot be read.") { Code = "source" };
        return new VersionSource(record, folder, engine, File.ReadAllText(codeFile), input, Texts(folder, input));
    }

    /// <summary>A new version with the edited narration and the chosen voice, rendered on this computer with the kept code (no model call).</summary>
    public async Task<VideoRecord> RevoiceAsync(RevoiceJob job, IProgress<VideoProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var source = job.Source;
        var input = source.Input;
        if (job.SceneTexts.Count != input.Scenes.Count)
        {
            throw new ArgumentException("One narration text per scene is needed.", nameof(job));
        }

        Ready(source.Engine);
        var id = Guid.NewGuid();
        var watch = Stopwatch.StartNew();
        var work = assembler.WorkFolder(id);
        var target = new VersionTarget();
        var voice = job.Voice;
        var steps = new VideoStepProgress(RevoiceWeights.Where(w => w.Step != VideoStepKind.Speech || voice is not null).ToList(), progress);
        logger.LogInformation("New version {Id} with a new voice started: {Engine}, voice {Voice}", id, source.Engine.Name,
            voice is null ? "off" : voice.Model.Provider + "/" + voice.Model.Id);
        return await assembler.GuardAsync(job.Profile.Id, voice?.Online, work, target, steps, watch, async () =>
        {
            steps.Report(VideoStepKind.Prepare, 0);
            runFolders.CopyProject(Path.Combine(source.Folder, VideoFolders.Source), layout.Project(work));

            // One read of what the version was made with (S1): its music, tempo, closing hold and render all come from it.
            var options = settings.ForVersion(source.Record);

            // The version's music (0.1.44): the track kept with the video is used again, nothing is made or paid for it.
            var music = await assembler.PrepareMusicAsync(options.Settings, source.Folder, work, cancellationToken).ConfigureAwait(false);
            steps.Finish(VideoStepKind.Prepare);

            var warnings = new List<string>();
            var clips = new List<SpeechClip?>();
            if (voice is null)
            {
                warnings.Add(VideoWarnings.SpeechOff);
                clips.AddRange(input.Scenes.Select(_ => (SpeechClip?)null));
            }
            else
            {
                var skipped = 0;
                var count = input.Scenes.Count;
                var pacing = styles.Pacing(options.Settings);
                steps.Report(VideoStepKind.Speech, 0, done: 0, total: count);
                for (var i = 0; i < count; i++)
                {
                    var (clip, words) = await SceneVoiceAsync(voice, job.Profile.ContentLanguage, i + 1, job.SceneTexts[i], work, pacing, steps, id, cancellationToken)
                        .ConfigureAwait(false);
                    skipped += words;
                    clips.Add(clip);
                    steps.Report(VideoStepKind.Speech, (i + 1.0) / count, done: i + 1, total: count);
                }

                warnings.Add(VideoWarnings.AiVoice);
                if (skipped > 0)
                {
                    warnings.Add(VideoWarnings.SpeechSkipped);
                    logger.LogWarning("The voice left out {Count} words it does not know; the subtitles still show them", skipped);
                }

                steps.Finish(VideoStepKind.Speech);
            }

            // C. timing: each scene lasts as long as its new clip (pauses included); a silent scene as long as its text takes to say.
            steps.Report(VideoStepKind.Timing, 0);
            var sources = input.Scenes.Select((s, i) =>
            {
                var script = job.SceneTexts[i];
                var spoken = MarkerText.Spoken(script);
                return new RenderSceneSource(s.Visual, spoken, s.Image, clips[i]?.DurationMs ?? SilentMs(script, input.Language), MarkerText.Transition(script));
            }).ToList();
            // The version keeps the video's own subtitles choice and template snapshot: off = the engine gets no captions and nothing is burned
            // in; a closing card gets its silent hold at the end again.
            var timed = RenderInputBuilder.Build(input.Title, input.Language, sources, input.Width, input.Height, input.Fps, input.Theme,
                styles.EndHoldMs(options.Settings, input.Language));

            // A video drawn by the app (0.1.33) keeps its scene plans, their beats timed again from the new sentences.
            Plans.PlanTiming.Carry(input, timed, clips.Select(c => c?.Spans).ToList());

            // 0.1.45: the kept music is laid again under the new timing, its scene changes on the beats.
            music = await assembler.Music.SettleAsync(music, options.Settings, timed, clips, work, align: true, cancellationToken, VideoMusicStep.Spender(steps, id),
                steps.MusicReporter, videoId: id)
                .ConfigureAwait(false);
            steps.Finish(VideoStepKind.Timing);
            var rendered = await assembler.RenderKeptAsync(source.Engine, source.Code, options, timed, work, steps, cancellationToken)
                .ConfigureAwait(false);
            options.Speech = voice is not null;
            warnings.AddRange(ImageWarnings(source.Record));
            var record = await assembler.SaveAsync(new VersionSave(id, job.Profile, source.Record.ConceptId, source.Record.Title, work, rendered, clips, target,
                folders.Next(Path.GetDirectoryName(source.Folder)!), options, source.Engine.RecordName(options.CodeMode), source.Record.CodeModel,
                voice is null ? string.Empty : voice.Model.Provider + "/" + voice.Model.Id + ":" + voice.Voice, source.Record.ImageModel, source.Record.PromptVersion,
                warnings, steps.Spent, [], watch) { Script = job.SceneTexts, Music = music }, steps, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("New version {Id} made in {Seconds:0} s with the kept code ({Usd} USD for the voice)", id, watch.Elapsed.TotalSeconds,
                record.TotalUsd);
            assembler.TryDelete(work);
            return record;
        }).ConfigureAwait(false);
    }

    /// <summary>
    /// A new version for another engine: new code from the code model for the same input (paid; one repair at most), the kept scene images
    /// and clips used again.
    /// </summary>
    public async Task<VideoRecord> RecodeAsync(RecodeJob job, IProgress<VideoProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var source = job.Source;
        var input = source.Input;
        Ready(job.Engine);

        // The video's concept, read once (review of 0.1.90): the new version's length is the concept's own when it is made in its direction.
        var concept = source.Record.ConceptId is { } conceptId
            ? await concepts.GetAsync(conceptId, cancellationToken).ConfigureAwait(false)
            : null;
        var id = Guid.NewGuid();
        var watch = Stopwatch.StartNew();
        var work = assembler.WorkFolder(id);
        var target = new VersionTarget();
        var steps = new VideoStepProgress(RecodeWeights, progress);
        logger.LogInformation("New version {Id} for {Engine} started (code model {Provider}/{Model})", id, job.Engine.Name, job.CodeModel.Model.Provider,
            job.CodeModel.Model.Id);
        return await assembler.GuardAsync(job.Profile.Id, job.CodeModel, work, target, steps, watch, async () =>
        {
            steps.Report(VideoStepKind.Prepare, 0);
            PlaceImages(source, job.Engine.Dialect, layout.Project(work));
            var clips = input.Scenes.Select(s => folders.Clip(source.Folder, s.Number))
                .Select(f => File.Exists(f) ? new SpeechClip(f, waves.DurationMs(f), 0, 0, "kept") : null).ToList();
            var options = settings.ForVersion(source.Record);
            var music = await assembler.PrepareMusicAsync(options.Settings, source.Folder, work, cancellationToken).ConfigureAwait(false);
            steps.Finish(VideoStepKind.Prepare);

            // 0.1.45: the kept timing stays (its scene changes were on the beats already); only the track is laid out again.
            music = await assembler.Music.SettleAsync(music, options.Settings, input, clips, work, align: false, cancellationToken, VideoMusicStep.Spender(steps, id),
                steps.MusicReporter, videoId: id)
                .ConfigureAwait(false);
            // Review of 0.1.72: a new version drawn by the app gets the profile's content kind in its plan prompt like the first one. Plan 0.1.90:
            // its length is the one of the direction the version is made in (its kept picture size), not of the profile's last chosen one; the
            // concept's own length when the concept was written in that direction.
            var made = new MadeVersionSource(job.Profile, concept, frames.Of(input.Width, input.Height).Format);
            var rendered = await assembler.CodeAndRenderAsync(job.Engine, job.CodeModel, options, input, work, id, steps, cancellationToken,
                new PlanContext { ContentKind = job.Profile.ContentKind, TargetSeconds = shape.SecondsOf(made) })
                .ConfigureAwait(false);
            var warnings = source.Record.Warnings.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w != VideoWarnings.NoThumbnail && !RenderOutcome.Codes.Contains(w) && !VideoWarnings.Motion.Contains(w)
                    && !VideoWarnings.Quality.Contains(w)).ToList();
            warnings.AddRange(rendered.Warnings());

            options.Engine = job.Engine.Kind;
            options.CodeProvider = job.CodeModel.Model.Provider;
            options.CodeModel = job.CodeModel.Model.Id;
            var record = await assembler.SaveAsync(new VersionSave(id, job.Profile, source.Record.ConceptId, source.Record.Title, work, rendered, clips, target,
                folders.Next(Path.GetDirectoryName(source.Folder)!), options, job.Engine.RecordName(options.CodeMode), job.CodeModel.Model.Provider + "/" + job.CodeModel.Model.Id,
                source.Record.SpeechModel, source.Record.ImageModel, rendered.PromptVersion, warnings, steps.Spent, [], watch) { Script = source.Texts, Music = music }, steps,
                cancellationToken).ConfigureAwait(false);
            logger.LogInformation("New version {Id} for {Engine} made in {Seconds:0} s ({Usd} USD)", id, job.Engine.Name, watch.Elapsed.TotalSeconds, record.TotalUsd);
            assembler.TryDelete(work);
            return record;
        }).ConfigureAwait(false);
    }

    /// <summary>
    /// How long a scene without a voice lasts: as long as its text takes to say, with the silence of its pauses (the first video and every new
    /// version time it the same way).
    /// </summary>
    public static long SilentMs(string? script, string language) =>
        VideoCostEstimator.Milliseconds(MarkerText.Spoken(script), language) + MarkerText.Silence(script);

    /// <summary>
    /// A scene's text to edit as kept in a version: its placeholders and the transition into it. The texts kept with a version (placeholders
    /// included) when there are as many as scenes; otherwise the spoken captions, each after its scene's transition placeholder.
    /// </summary>
    private IReadOnlyList<string> Texts(string folder, RenderInput input)
    {
        var file = Path.Combine(folder, VideoFolders.ScriptFile);
        if (File.Exists(file))
        {
            try
            {
                if (JsonSerializer.Deserialize(File.ReadAllText(file), CoreJsonContext.Default.ListString) is { } script && script.Count == input.Scenes.Count)
                {
                    return script;
                }
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "The edited narration of a version could not be read; its spoken text is used");
            }
        }

        return input.Scenes.Select(s => WithTransition(s.Transition, s.Caption, input.Language)).ToList();
    }

    /// <summary>
    /// <paramref name="text"/> after the placeholder of <paramref name="transition"/> in <paramref name="language"/> (a scene's edit text starts
    /// with how the scene begins); the text alone when there is no transition.
    /// </summary>
    public static string WithTransition(string transition, string text, string language)
    {
        var marker = MarkerCatalog.Of(MarkerKind.Transition).FirstOrDefault(m => m.Transition == transition);
        return marker is null || transition.Length == 0 ? text : (marker.TokenOf(language) + " " + text).TrimEnd();
    }

    /// <summary>One scene's new clip (<see cref="SceneNarrator"/>), with what it cost spent in <paramref name="steps"/>; a voice that fails stops the version.</summary>
    private async Task<(SpeechClip? Clip, int Skipped)> SceneVoiceAsync(SpeechSetup voice, string language, int number, string text, string work,
        NarrationPacing pacing, IVideoStepProgress steps, Guid id, CancellationToken cancellationToken)
    {
        decimal cost = 0;
        try
        {
            var clip = await narrator.VoiceAsync(voice, language, number, text, work, pacing, usd => cost += usd, cancellationToken).ConfigureAwait(false);
            return (clip, clip?.SkippedWords.Count ?? 0);
        }
        catch (Exception ex) when (ex is SpeechException or InvalidDataException)
        {
            // The user asked for this voice: a version without it is not made (the first make goes on silent instead).
            throw new VideoException("The voice could not be made: " + ex.Message, ex) { Code = "speech" };
        }
        finally
        {
            // Online parts made before a failure (or a cancel) were paid for: counted either way.
            if (cost > 0)
            {
                steps.Spend(new VideoCost { VideoId = id, Step = PipelineSteps.Speech, Usd = cost, Exact = false });
            }
        }
    }

    /// <summary>
    /// The kept scene images go where the new engine (<paramref name="dialect"/>) and the app's checks look for them, nothing of the old
    /// engine. They are read from the kept source's root (every version has them there; since 1 Dec 2026 a HyperFrames version has no public/
    /// copy, plan L3), so a version for an engine that reads public/ gets them there too.
    /// </summary>
    private static void PlaceImages(VersionSource source, Engines.IEngineDialect dialect, string project)
    {
        var kept = Path.Combine(source.Folder, VideoFolders.Source);
        Directory.CreateDirectory(project);
        foreach (var image in source.Input.Scenes.Select(s => s.Image).Where(i => i.Length > 0).Distinct(StringComparer.Ordinal))
        {
            var file = Path.Combine(kept, image);
            if (File.Exists(file) && !Path.IsPathRooted(image) && !image.Contains("..", StringComparison.Ordinal))
            {
                dialect.PlaceImage(project, file, image);
            }
        }
    }

    /// <summary>The warnings about the images of the version a new one starts from (the images are the same, so the note stays).</summary>
    private static IEnumerable<string> ImageWarnings(VideoRecord record) =>
        record.Warnings.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(w => w is VideoWarnings.SamplesNone);

    private void Ready(IVideoEngine engine)
    {
        var status = engine.Status();
        if (!status.Ready)
        {
            logger.LogWarning("New version not started: {Engine} is not installed (missing: {Missing})", engine.Name, string.Join(", ", status.Missing));
            throw new VideoException($"{engine.Name} is not installed (missing: {string.Join(", ", status.Missing)}).") { Code = "missing" };
        }
    }
}
