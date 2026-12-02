using System.Text.Json;
using TMConcept.Core.Media;
using TMConcept.Core.Paths;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>
/// H + I (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>, the folder's files as <see cref="IAssemblyStep"/>s):
/// subtitles from the input's captions, timed by the spoken parts around the pauses (<see cref="SubtitleBuilder.Sources"/>; burned in when
/// chosen), the clips joined with the silent video into the work folder (with a fade through black at the start of each scene with a soft
/// transition, see <see cref="RenderInputBuilder.Fades"/>), then the version folder gets only finished files — subtitles, the narration text,
/// the engine project as it rendered and the clips, the video, the motion check's frame strips (0.1.41), the thumbnail — and the record with
/// its cost lines and warnings is saved.
/// </summary>
public sealed class VersionSaver(IMediaTools media, IVideoStore videos, IAppPaths paths, TimeProvider clock, ISubtitleTimingStep subtitleTiming,
    IStyleResolver styles, IVideoWorkLayout layout, IMuxOverlaySource overlays, IMuxMusicMix musicMix, IEnumerable<IAssemblyStep> folderSteps,
    IWordHighlight highlight)
    : IVersionSaver
{
    private readonly IReadOnlyList<IAssemblyStep> _folderSteps = [.. folderSteps];

    /// <inheritdoc />
    public async Task<VideoRecord> SaveAsync(VersionSave save, IVideoStepProgress steps, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(steps);
        var input = save.Input;
        var clips = save.Clips;
        var cueSources = input.Scenes.Select(s => new SubtitleSource((long)Math.Round(s.StartSeconds * 1000),
            clips.ElementAtOrDefault(s.Number - 1)?.DurationMs ?? (long)Math.Round(s.DurationSeconds * 1000), s.Caption)).ToList();
        // 0.1.48: the line leaves room for a growing highlighted word (F6), and the words are timed by the voice when whisper.cpp is there (F5).
        // Subtitles that are not drawn (a template without them, or subtitles off) are not heard: no whisper.cpp run for the SRT file alone.
        var timing = await subtitleTiming.BuildAsync(input, clips, save.Profile.ContentLanguage,
            SubtitleBuilder.LineLength(input.Width, input.Height, highlight.GrowPercent(save.Options.Settings)),
            styles.SubtitlesOn(save.Options), cancellationToken).ConfigureAwait(false);
        var cues = timing.Cues;
        var overlay = await overlays.OverlayAsync(save, cues, cancellationToken).ConfigureAwait(false);
        var music = save.Music is { } prepared ? musicMix.Of(prepared, save.Options.Settings!.Music, clips, input) : null;
        var narration = clips.Select((c, i) => (Clip: c, Start: (long)Math.Round(input.Scenes[i].StartSeconds * 1000))).Where(x => x.Clip is not null)
            .Select(x => new MuxClip(x.Clip!.File, x.Start)).ToList();
        var muxed = layout.PartialVideo(save.Work);
        steps.Report(VideoStepKind.Mux, 0.1);
        try
        {
            await media.MuxAsync(save.Work, new MuxRequest(save.Render.Request.Output, narration, overlay, music, RenderInputBuilder.Fades(input), muxed),
                cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException ex)
        {
            throw new VideoException("Joining video and narration failed: " + ex.Message, ex) { Code = "mux" };
        }

        var folder = save.TargetFolder;
        save.Target.Folder = folder;
        save.Target.Created = !Directory.Exists(folder);
        Directory.CreateDirectory(folder);
        var assembly = new VersionAssembly
        {
            Save = save,
            Steps = steps,
            Folder = folder,
            Muxed = muxed,
            Output = Path.Combine(folder, VideoFolders.VideoFile),
            Timing = timing,
            SceneTexts = cueSources,
        };
        foreach (var step in _folderSteps)
        {
            await step.RunAsync(assembly, cancellationToken).ConfigureAwait(false);
        }

        var record = new VideoRecord
        {
            Id = save.Id,
            ConceptId = save.ConceptId,
            ProfileId = save.Profile.Id,
            Title = save.Title,
            Folder = LibraryPaths.Relative(paths.LibraryDirectory, folder),
            FileName = VideoFolders.VideoFile,
            ThumbnailName = assembly.Thumbnail ? VideoFolders.ThumbnailFile : string.Empty,
            DurationMs = (long)Math.Round(input.DurationSeconds * 1000),
            Width = input.Width,
            Height = input.Height,
            Fps = input.Fps,
            SizeBytes = new FileInfo(assembly.Output).Length,
            Engine = save.EngineName,
            CodeModel = save.CodeModel,
            SpeechModel = save.SpeechModel,
            ImageModel = save.ImageModel,
            SettingsJson = JsonSerializer.Serialize(save.Options, CoreJsonContext.Default.VideoOptions),
            PromptVersion = save.PromptVersion,
            TotalUsd = save.Spent.Sum(c => c.Usd),
            CostExact = save.Spent.All(c => c.Exact),
            ElapsedMs = save.Watch.ElapsedMilliseconds,
            // No frame that is not black for the thumbnail: a yellow warning (until 0.1.29 only a log line, and an empty video was "ready").
            Warnings = string.Join(',', save.Warnings.Where(w => !VideoWarnings.Motion.Contains(w) && !VideoWarnings.Subtitles.Contains(w))
                .Concat(assembly.Warnings)
                .Concat(timing.Warnings)
                .Concat(assembly.Thumbnail ? [] : [VideoWarnings.NoThumbnail]).Distinct()),
            CreatedAtUtc = clock.GetUtcNow(),
        };
        await videos.AddAsync(record, [.. save.ExtraCosts, .. save.Spent], CancellationToken.None).ConfigureAwait(false);
        steps.Finish(VideoStepKind.Save);
        return record;
    }
}
