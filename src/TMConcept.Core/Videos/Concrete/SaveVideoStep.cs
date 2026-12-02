using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Videos;

/// <summary>
/// H + I · mux into the work folder, then the finished file is moved into the library's version folder (<see cref="VideoFolders"/>); the
/// subtitles, the narration text, the engine project as it rendered and the scene clips; the thumbnail, the video and its cost rows (with the
/// concept's share of its generation run as a line of its own, outside the video's total); the concept marked produced, the work files and
/// the concept's kept scene images removed (<see cref="VideoAssembler.SaveAsync"/>, shared with the later versions).
/// </summary>
public sealed class SaveVideoStep(IVideoAssembler assembler, IConceptBoard concepts, IRunStore runs, IAppPaths paths, TimeProvider clock,
    IVideoWorkLayout layout, ILogger<SaveVideoStep> logger, Plans.IPlanDrawer drawer) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 800;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices) => [(VideoStepKind.Mux, 5), (VideoStepKind.Save, 2)];

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var job = run.Job;
        var profile = job.Profile;
        var options = job.Options;
        var engine = run.Engine;
        var rendered = run.Rendered ?? throw new InvalidOperationException("The video is saved after the render.");
        var voice = run.Voice;
        var imageModel = run.ImageModel;
        var folder = Path.Combine(LibraryFolder(profile, job.Concept), VideoFolders.FirstVersion);
        var record = await assembler.SaveAsync(new VersionSave(run.Id, profile, job.Concept.Id, job.Concept.Title, run.Work, rendered, run.Clips, run.Target, folder,
            options, engine.RecordName(options.CodeMode), job.CodeModel.Model.Provider + "/" + job.CodeModel.Model.Id,
            voice is not null ? voice.Model.Provider + "/" + voice.Model.Id + ":" + voice.Voice : string.Empty,
            imageModel is not null ? imageModel.Model.Provider + "/" + imageModel.Model.Id : run.Choices.ImagesOn ? options.Images : string.Empty,
            drawer.Draws(engine.Dialect, options.Settings) ? "plan-" + Plans.PlanPrompt.Version : rendered.PromptVersion, run.Warnings,
            run.Steps.Spent, await ConceptShareAsync(job.Concept, run.Id).ConfigureAwait(false), run.Watch)
        {
            // Each scene's text with its placeholders and the transition into it: a new version is edited from this.
            Script = run.Scenes.Select(s => VideoRemaker.WithTransition(s.Transition, s.Script, profile.ContentLanguage)).ToList(),
            Music = run.Music,
            Quality = run.Reviewed ? run.Report : null,
        }, run.Steps,
            cancellationToken).ConfigureAwait(false);
        // Through the board (0.1.82): every page that lists the concept sees it produced at once.
        await concepts.SetStatusAsync([job.Concept.Id], ConceptStatus.Produced, this, CancellationToken.None).ConfigureAwait(false);
        logger.LogInformation("Video {Id} made in {Seconds:0} s ({Engine}, {Usd} USD)", run.Id, run.Watch.Elapsed.TotalSeconds, engine.Name, record.TotalUsd);
        assembler.TryDelete(run.Work);
        assembler.TryDelete(layout.SceneImageFolder(job.Concept.Id));
        run.Record = record;
    }

    /// <summary>
    /// The concept's share of the run it was generated in (that run's cost ÷ the concepts it kept), as a cost line of its own: shown first in
    /// the video's cost details, but not in the video's total (the run is counted once, in the month's spending of the concept runs).
    /// Nothing when the concept has no run (made by hand) or the run is gone. The AI edits of the concept that no earlier video recorded
    /// follow as lines of their own (<see cref="VideoCostBreakdown.ConceptEdits"/>), outside the total too.
    /// </summary>
    private async Task<IReadOnlyList<VideoCost>> ConceptShareAsync(Concept concept, Guid videoId)
    {
        var lines = new List<VideoCost>();
        if (concept.RunId is { } runId && await runs.GetAsync(runId, CancellationToken.None).ConfigureAwait(false) is { } run)
        {
            var share = VideoCostBreakdown.ConceptShare(run.ActualUsd, run.Accepted);
            if (share > 0)
            {
                lines.Add(new VideoCost { VideoId = videoId, Step = PipelineSteps.Concepts, RunId = runId, Usd = share, Exact = run.CostExact });
            }
        }

        // The AI edits of the concept no earlier video recorded (0.1.25: edit runs name their concept), one line each, outside the total
        // like the share. A free edit (a local model) stores no line.
        foreach (var edit in await runs.ConceptEditsNotInVideosAsync(concept.Id, CancellationToken.None).ConfigureAwait(false))
        {
            if (edit.ActualUsd > 0)
            {
                lines.Add(new VideoCost { VideoId = videoId, Step = VideoCostBreakdown.ConceptEdits, RunId = edit.Id, Usd = edit.ActualUsd, Exact = edit.CostExact });
            }
        }

        return lines;
    }

    private string LibraryFolder(Profile profile, Concept concept)
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"{clock.GetLocalNow():yyyy-MM-dd}-{concept.Number}-{LibraryPaths.SafeName(concept.Title)}");
        var folder = Path.Combine(paths.LibraryDirectory, LibraryPaths.SafeName(profile.Name), name);
        for (var i = 2; Directory.Exists(Path.Combine(folder, VideoFolders.FirstVersion)); i++)
        {
            folder = Path.Combine(paths.LibraryDirectory, LibraryPaths.SafeName(profile.Name), name + "-" + i.ToString(CultureInfo.InvariantCulture));
        }

        return folder;
    }
}
