using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The background music of a run (0.1.44 C3, 0.1.45 C4 + F7 + F8). <see cref="PrepareAsync"/> runs before anything is paid for: the user's own
/// file or a picked library / Openverse track is copied into the work folder and read by ffprobe; a library chosen by the concept is only
/// checked to be installed. <see cref="SettleAsync"/> runs once the scenes are timed (after the scene plan when the concept chooses): the
/// library track is chosen from the plan's music hints (<see cref="MusicMatcher"/>), the track is read by ffmpeg and measured (beat grid,
/// loudness), the scene changes inside the music move onto its beats (<see cref="BeatAligner"/>), the track's entry point and loop are laid out
/// (<see cref="MusicBedPlanner"/>) and written by ffmpeg. A track that cannot be measured or laid out plays as it is (logged); a missing,
/// damaged or silent file, or a library that is not installed, stops the video with <c>music</c> (rule 17).
/// 0.1.46 (C5): generated music is checked in <see cref="PrepareAsync"/> (its model known, installed, with a key) and made in
/// <see cref="SettleAsync"/> — after the narration, with the scene plan's music hints in its prompt — by the local model under the graphics
/// card lock (one local model at a time, with the memory rules of <see cref="IGpuCoordinator"/>) or by an online model, whose price is spent
/// as the video's "music" cost line. Music 1 (2 Dec 2026): the piece is the video's length, made in pieces joined by a cross-fade when the
/// model makes less at once, with the model's saved settings (<see cref="IMusicProducer"/>); only beyond the longest piece the app asks
/// (<see cref="MusicGenerationRules.MaxSeconds"/>) or with a model that does not join pieces is it looped (F8). A failure stops the video with
/// <c>music</c> (the queue's night mode then goes on with the next video). A new version uses the piece kept with the version: the music is
/// never made again for another voice or engine (rule 12).
/// S2 (28 Nov 2026): what a source needs before the start is its handler's (<see cref="IMusicSourceHandler.PrepareAsync"/>, one class per
/// <see cref="MusicSource"/>, nothing here branches on the source); the piece is made by the <see cref="IMusicProducer"/> the music page uses too.
/// Music 3 (3 Dec 2026; TODO "video sayfası müziği" (4), (5)): the piece is asked with the profile's music form, the hints filling what it
/// leaves open (<see cref="IVideoMusicBrief"/>), composed by the model the same way the "Müzik üret" page does it (<see cref="IMusicRequestComposer"/>),
/// and kept in "Müziklerim" named after the video and its theme (<see cref="IVideoMusicKeeper"/>); the video plays its own copy.
/// </summary>
public sealed class VideoMusicStep(IMusicLibrary library, IMusicAudio audio, Music.IMusicAssetEntries assetEntries,
    IVideoMusicBrief brief, Speech.INarrationSilence silence, ILogger<VideoMusicStep> logger, IMusicSourceCatalog sources,
    IMusicProducer producer, IMusicFileCopier copier, ITempoCatalog tempos, IAssetLedger ledger, IMusicMatcher matcher, IMusicRequestComposer composer,
    IVideoMusicKeeper keeper)
    : IVideoMusicStep
{
    /// <summary>The laid-out track's name in the work folder's music folder.</summary>
    public const string BedName = "bed.flac";

    /// <summary>
    /// The template's background music for a run, checked before anything is paid for: off = <c>null</c>. A new version uses the copy kept in
    /// <paramref name="keptVersion"/>'s <see cref="VideoFolders.Music"/> folder with its asset record line, so it sounds the same even when the
    /// original was moved or the library removed.
    /// </summary>
    public async Task<PreparedMusic?> PrepareAsync(IMusicSettings? style, string? keptVersion, string work, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(work);
        if (!sources.Plays(style))
        {
            return null;
        }

        // The version's own copy first (music 3): it needs no source, so a version kept from before a source changed is made as it was.
        var music = style!.Music;
        if ((keptVersion is null ? null : KeptMusic(keptVersion)) is { } kept)
        {
            var keptEntry = (await ledger.ReadAsync(keptVersion!, cancellationToken).ConfigureAwait(false)).FirstOrDefault(e => e.Kind == AssetKinds.Music);
            return await copier.CopyAsync(kept, keptEntry ?? assetEntries.Own(music, kept), "kept with the video", work, cancellationToken).ConfigureAwait(false);
        }

        if (sources.Find(music.Source) is not { } handler)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The template's music source {Source} cannot be made by this version; the video is stopped", music.Source);
            throw new VideoException($"The music source {music.Source} is not available in this version.") { Code = "music" };
        }

        return await handler.PrepareAsync(music, work, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Lays the music under the timed <paramref name="input"/> (and, with <paramref name="align"/>, moves its scene changes onto the beats; the
    /// scene plans' beats are timed again). Returns the music to mix; <paramref name="music"/> null = null.
    /// </summary>
    /// <param name="spend">Gets what generated music cost (its USD and whether that is exact) as soon as it is made (0.1.46).</param>
    /// <param name="progress">Gets how far the music model is while it makes the piece (0.1.61; the video's step row shows it).</param>
    /// <param name="videoHint">
    /// The music the image prompt call chose for a video the app does not plan (0.1.72, <see cref="VideoRun.MusicHint"/>): it chooses the mood,
    /// style and tempo when no scene has a plan hint (before, such a video always got the calm cinematic defaults). The music still covers the
    /// whole video (the window comes from the scene plans only).
    /// </param>
    /// <param name="videoId">The video the piece is made for (music 3: its link in "Müziklerim"); null = none.</param>
    public async Task<PreparedMusic?> SettleAsync(PreparedMusic? music, IVideoSettings? style, RenderInput input, IReadOnlyList<SpeechClip?> clips, string work,
        bool align, CancellationToken cancellationToken, Action<decimal, bool>? spend = null, IProgress<MusicProgress>? progress = null,
        MusicHint? videoHint = null, Guid? videoId = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(clips);
        if (music is null || input.Scenes.Count == 0)
        {
            return music;
        }

        var hints = input.Scenes.Select(s => s.Plan?.Music).ToList();
        IReadOnlyList<MusicHint?> wanted = videoHint is not null && hints.All(h => h is null) ? [videoHint] : hints;
        var tempo = tempos.Of(style);
        if (music.Generate is { } generate)
        {
            music = await GenerateAsync(generate, style?.Music ?? new VideoMusic(), wanted, tempo, input, videoId, work, spend, progress,
                cancellationToken).ConfigureAwait(false);
        }
        else if (music.Automatic)
        {
            music = await ChooseAsync(wanted, tempo, work, cancellationToken).ConfigureAwait(false);
        }

        var window = MusicWindows.Of(hints, input.Scenes.Count);
        var samples = await ReadAsync(music.File, work, cancellationToken).ConfigureAwait(false);
        if (samples is null)
        {
            logger.LogWarning("The music could not be measured; it plays from its start, looped when short");
            return music with { Placement = Place(input, window, null, 0) };
        }

        var (grid, energy) = await Task.Run(() => (BeatTracker.Analyze(samples, MusicLibraryRules.SampleRate),
            MusicBedPlanner.Measure(samples, MusicLibraryRules.SampleRate)), cancellationToken).ConfigureAwait(false);
        var startSeconds = input.Scenes[window.FirstScene].StartSeconds;

        // The user's own file and a generated piece play from their start (only a library or picked track takes its strongest opening; a
        // generated piece was made for this video and opens as its model made it).
        var entry = music.Entry.License == AssetLicenses.OwnFile || music.Entry.License.StartsWith(AssetLicenses.GeneratedPrefix, StringComparison.Ordinal)
            ? 0
            : MusicBedPlanner.Entry(energy, grid, End(input, window) - startSeconds);
        var moved = 0;
        if (align && grid is not null)
        {
            // The first beat after the entry, in the video's time (the entry is on a bar line unless the file plays from its start).
            var offset = ((grid.FirstBeatSeconds - entry) % grid.BeatSeconds + grid.BeatSeconds) % grid.BeatSeconds;
            moved = Align(input, clips, window, grid, startSeconds + offset, tempo);
        }

        Louder(input, energy, startSeconds, entry);
        var need = End(input, window) - startSeconds;
        var tail = MusicBedPlanner.TailEnd(energy);
        if (tail <= entry + MusicLibraryRules.MinCrossfadeSeconds)
        {
            logger.LogWarning("The music has almost no sound after its entry; it plays from its start, looped when short");
            return music with { Placement = Place(input, window, null, 0) };
        }

        var bed = MusicBedPlanner.Plan(entry, need, tail, grid);
        var output = Path.Combine(work, VideoFolders.Music, BedName);
        var made = false;
        try
        {
            made = await audio.RenderBedAsync(music.File, bed, output, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The music's entry and loop could not be written");
        }

        logger.LogInformation("Music: {Name}, {Bpm} bpm (first beat {First:0.000} s), entry {Entry:0.00} s, {Copies} copies with {Fade:0.00} s cross-fades, "
            + "{Moved} scene changes moved onto the beat, scenes {From}-{To}{Laid}", music.Entry.Name, grid?.Bpm ?? 0, grid?.FirstBeatSeconds ?? 0, entry,
            bed.Copies, bed.CrossfadeSeconds, moved, window.FirstScene + 1, window.LastScene + 1, made ? string.Empty : " (played as it is)");
        return music with { Placement = Place(input, window, made ? output : null, made ? bed.TotalSeconds : 0) };
    }

    /// <summary>
    /// Makes the piece (music 3: the profile's form, the hints filling what it leaves open; the local model under the graphics card lock),
    /// spends its price, copies it into the work folder like any other track and keeps it in "Müziklerim" linked to the video. Any failure of
    /// the piece stops the video with <c>music</c>; a failure to keep it only says so (the video plays its own copy).
    /// </summary>
    private async Task<PreparedMusic> GenerateAsync(ResolvedModel model, VideoMusic settings, IReadOnlyList<MusicHint?> hints, ITempoProfile tempo,
        RenderInput input, Guid? videoId, string work, Action<decimal, bool>? spend, IProgress<MusicProgress>? progress, CancellationToken cancellationToken)
    {
        var ask = brief.Of(settings, hints, tempo);
        var folder = Path.Combine(work, MusicGenerationRules.WorkFolder);
        Directory.CreateDirectory(folder);
        IComposedMusic composed;
        GeneratedMusic made;
        try
        {
            // The same plan, prompt and request as a piece of the music page: whether it sings (the form's words, or a model that writes its
            // own when the form is not instrumental) decides one piece or joined pieces (review of music 2: the one rule, IMusicProducer.Sung).
            composed = composer.Compose(model, ask.Form, ask.Names, input.DurationSeconds, folder, MusicGenerationRules.DefaultSeed, ask.Bpm);
            logger.LogInformation("Music generation: {Model}, {Seconds} s, {Words} (prompt: {Prompt})", ModelBase.KeyOf(model.Model), composed.Request.Seconds,
                composed.Prompt.Sung ? "with words" : "instrumental", composed.Prompt.Text);

            // The shared producer: the graphics card's lock for a local model (the narration's worker has ended, an image model is unloaded first).
            made = await producer.ProduceAsync(composed.Request with { Progress = progress }, cancellationToken).ConfigureAwait(false);
        }
        catch (MusicGenerationException ex)
        {
            // Review of music 1: the pieces made before a later piece or the join failed are billed; the video's music cost line counts them.
            if (ex.ChargedUsd > 0)
            {
                spend?.Invoke(ex.ChargedUsd, ex.ChargedExact);
            }

            // Rule 17: a failure stops the video (shown, logged in red); in night mode the queue goes on with the next one.
            logger.LogError(Activity.LogEvents.OnScreen, ex, "The music could not be made by {Model}; the video is stopped", model.Model.Name);
            throw new VideoException("The music could not be made: " + ex.Message, ex) { Code = ex.Code == MusicFailure.Memory ? "memory" : "music" };
        }

        if (made.Usd > 0)
        {
            spend?.Invoke(made.Usd, made.Exact);
        }

        logger.LogInformation("Music made by {Model} ({Usd} USD{Exact})", model.Model.Name, made.Usd, made.Exact ? string.Empty : ", estimated");
        var prepared = await copier.CopyAsync(made.File, assetEntries.Generated(model.Model), "made for this video", work, cancellationToken).ConfigureAwait(false);

        // Part (5) of the music group: every piece a video makes goes into "Müziklerim" (its file moves there; the video has its copy above).
        // Not cancellable (review of music 3): the piece is paid for and keeping it is a local move, one ffprobe call and one index write; a
        // stop inside that work left the moved file in the folder with no index line, a paid piece no list shows and no sweep removes.
        await keeper.KeepAsync(new GeneratedPiece(made.File, string.Empty, ModelBase.KeyOf(model.Model), composed.Prompt.Text, string.Empty, made.Usd,
            composed.Request.Bpm ?? 0) { VideoId = videoId, VideoTitle = input.Title, Theme = ask.Theme }, CancellationToken.None).ConfigureAwait(false);
        return prepared;
    }

    /// <summary>The spending of generated music as the video's <see cref="Pipeline.PipelineSteps.Music"/> cost line (0.1.46).</summary>
    public static Action<decimal, bool> Spender(IVideoStepProgress steps, Guid videoId)
    {
        ArgumentNullException.ThrowIfNull(steps);
        return (usd, exact) => steps.Spend(new VideoCost { VideoId = videoId, Step = Pipeline.PipelineSteps.Music, Usd = usd, Exact = exact });
    }

    /// <summary>The library track for the hints (only installed tracks); stops the video when there is none.</summary>
    private async Task<PreparedMusic> ChooseAsync(IReadOnlyList<MusicHint?> hints, ITempoProfile tempo, string work, CancellationToken cancellationToken)
    {
        var installed = library.Tracks.Where(t => library.FileOf(t) is not null).ToList();
        if (matcher.Choose(installed, hints, tempo) is not { } choice)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The music library is not installed; the video is stopped");
            throw new VideoException("The music library is not installed.") { Code = "music" };
        }

        logger.LogInformation("Library music chosen by the concept: {Title} (score {Score}{Nearest}; hints {Hints})", choice.Track.Title, choice.Score,
            choice.Nearest ? ", nearest style" : string.Empty, hints.Count(h => h is not null));
        var file = library.FileOf(choice.Track)!;
        return await copier.CopyAsync(file, assetEntries.Track(choice.Track, file), "chosen by the concept", work, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Moves the scene changes inside the music onto its beats; returns how many moved.</summary>
    private int Align(RenderInput input, IReadOnlyList<SpeechClip?> clips, MusicWindow window, BeatGrid grid, double startSeconds, ITempoProfile tempo)
    {
        var frames = input.Scenes.Select(s => s.FrameCount).ToList();
        var slack = input.Scenes.Select((s, i) => Slack(s, i < clips.Count ? clips[i] : null, input.Fps)).ToList();
        var aligned = BeatAligner.Align(frames, slack, input.Fps, startSeconds, grid, tempo.BeatTolerance, window.FirstScene, window.LastScene);
        var moved = aligned.Where((f, i) => f != frames[i]).Count();
        if (moved > 0)
        {
            RenderInputBuilder.Retime(input, aligned);
            Plans.PlanTiming.Carry(input, input, clips.Select(c => c?.Spans).ToList());
        }

        return moved;
    }

    /// <summary>The frames a scene may lose: its clip's silence after the last word, less what stays (none for a silent scene).</summary>
    private int Slack(RenderScene scene, SpeechClip? clip, int fps)
    {
        if (clip is null)
        {
            return 0;
        }

        long spokenEnd;
        try
        {
            spokenEnd = silence.Spoken(clip.File) is { Count: > 0 } spoken ? spoken[^1].EndMs : clip.DurationMs;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException)
        {
            // 0.1.77 log sweep: no silent catch. The scene keeps its whole clip (no frames taken from its silence).
            logger.LogWarning(ex, "Scene {Scene}: its narration clip could not be read for the silence after the last word; nothing is taken from it",
                scene.Number);
            spokenEnd = clip.DurationMs;
        }

        var free = (scene.FrameCount / (double)fps) - (spokenEnd / 1000.0) - MusicLibraryRules.KeepSilenceSeconds;
        return free > 0 ? (int)Math.Floor(free * fps) : 0;
    }

    /// <summary>Scene changes on loud music take a shorter transition (F1).</summary>
    private static void Louder(RenderInput input, MusicEnergy energy, double startSeconds, double entry)
    {
        var factors = BeatAligner.TransitionFactors(input.Scenes.Select(s => s.StartSeconds).ToList(), energy,
            t => t >= startSeconds ? entry + (t - startSeconds) : null);
        for (var i = 0; i < input.Scenes.Count; i++)
        {
            if (factors[i] < 1 && input.Scenes[i].Plan is { TransitionSeconds: > 0 } plan)
            {
                plan.TransitionSeconds = Math.Round(plan.TransitionSeconds * factors[i], 2);
            }
        }
    }

    /// <summary>Where the window ends in the video (the video's end when it ends with the last scene).</summary>
    private static double End(RenderInput input, MusicWindow window) =>
        window.LastScene >= input.Scenes.Count - 1 ? input.DurationSeconds : input.Scenes[window.LastScene].StartSeconds + input.Scenes[window.LastScene].DurationSeconds;

    private static MusicPlacement Place(RenderInput input, MusicWindow window, string? bed, double bedSeconds)
    {
        var start = input.Scenes[window.FirstScene].StartSeconds;
        double? end = window.LastScene >= input.Scenes.Count - 1 ? null : End(input, window);
        var fadeIn = window.FadeIn ? MusicLibraryRules.WindowFadeSeconds : start > 0 ? 0.05 : 0;
        var fadeOut = window.FadeOut ? MusicLibraryRules.WindowFadeSeconds : 0.05;
        return new MusicPlacement(bed, bedSeconds, start, end, fadeIn, fadeOut);
    }

    private async Task<float[]?> ReadAsync(string file, string work, CancellationToken cancellationToken)
    {
        try
        {
            return await audio.ReadMonoAsync(file, MusicLibraryRules.SampleRate, MusicLibraryRules.MaxAnalysisSeconds, Path.Combine(work, VideoFolders.Music),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The music could not be read for its beats");
            return null;
        }
    }

    /// <summary>The music kept in a version folder (the first file of its <see cref="VideoFolders.Music"/> folder); null when it has none.</summary>
    private static string? KeptMusic(string versionFolder)
    {
        var folder = Path.Combine(versionFolder, VideoFolders.Music);
        return Directory.Exists(folder) ? Directory.EnumerateFiles(folder).Order(StringComparer.Ordinal).FirstOrDefault() : null;
    }
}
