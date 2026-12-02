using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoDetails" />
public sealed class VideoDetails(IVideoStore videos, IConceptStore concepts, Core.Runs.IRunStore runs, IVersionTrimmer trimmer, IAppText text,
    ILogger<VideoDetails> logger, Core.Videos.IQualityReportFile qualityReports) : VideoDetailsBase
{
    /// <inheritdoc />
    protected override async Task<(string Details, string Concept)> TextsAsync(VideoRowViewModel row)
    {
        var costs = await videos.CostsAsync(row.Video.Id, CancellationToken.None).ConfigureAwait(true);
        var v = row.Video;
        var details = new StringBuilder();
        details.Append(text.Format("produced.detail.engine", v.Engine, v.CodeModel)).Append('\n')
            .Append(text.Format("produced.detail.size", v.Width, v.Height, v.Fps, (v.SizeBytes / 1_000_000.0).ToString("0.0", CultureInfo.InvariantCulture))).Append('\n')
            .Append(text.Format("produced.detail.speech", v.SpeechModel.Length > 0 ? v.SpeechModel : text["produced.detail.none"])).Append('\n')
            .Append(text.Format("produced.detail.images", v.ImageModel.Length == 0 ? text["produced.detail.images_none"]
                : v.ImageModel == Core.Images.ImageSources.Samples ? text["step.images.samples"] : v.ImageModel)).Append('\n')
            .Append(text.Format("produced.detail.elapsed", (v.ElapsedMs / 1000.0).ToString("0", CultureInfo.InvariantCulture))).Append('\n');

        // In the order of the work: concept share (with its run's numbers), the concept's AI edits (0.1.25; older videos have no such line),
        // narration text, image prompts, images, narration audio, video code, total. The share is stored with the video; a missing one is
        // worked out from the concept's run, or said unknown.
        var concept = v.ConceptId is { } conceptId ? await concepts.GetAsync(conceptId, CancellationToken.None).ConfigureAwait(true) : null;
        var run = concept?.RunId is { } runId ? await runs.GetAsync(runId, CancellationToken.None).ConfigureAwait(true) : null;
        var share = VideoCostBreakdown.Share(costs, concept, run, row.Version is null or 1);
        details.Append(ShareText(share)).Append('\n');
        foreach (var line in VideoCostBreakdown.Lines(costs).Where(l => l.Step != Core.Pipeline.PipelineSteps.Concepts))
        {
            var label = text["produced.cost." + line.Step] + (line.Count > 1 ? " ×" + line.Count.ToString(CultureInfo.InvariantCulture) : string.Empty);
            var kind = line.Step == VideoCostBreakdown.NarrationText ? text["produced.cost.free"] : line.Exact ? text["produced.exact"] : text["produced.estimated"];
            details.Append(text.Format("produced.detail.cost", label, text.Usd(line.Usd), kind)).Append('\n');
        }

        // The video's own total excludes the concept share and the concept's AI edits (those runs are counted once, in the month's
        // spending); the total line adds them.
        details.Append(TotalText(v.TotalUsd, share, VideoCostBreakdown.EditsUsd(costs))).Append('\n');
        foreach (var warning in v.Warnings.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            details.Append("• ").Append(text["produced.note." + warning]).Append('\n');
        }

        // F11 + F14 (0.1.50): the quality mode's report of this version, read off the window's thread.
        if (await Task.Run(() => qualityReports.ReadAsync(row.Folder, CancellationToken.None)).ConfigureAwait(true) is { } quality)
        {
            details.Append(QualityText(quality));
        }

        details.Append(text.Format("produced.detail.folder", row.Folder));
        var prompt = concept is null
            ? text["produced.prompt.gone"]
            : text.Format("produced.prompt", concept.Title, concept.Summary, v.PromptVersion.Length > 0 ? v.PromptVersion : "1", concept.Content);
        return (details.ToString(), prompt);
    }

    /// <summary>
    /// The scenes of a video as it was rendered (<c>source/input.json</c> of its version folder: what is on screen, the whole narration and the
    /// length of each scene). Nothing when the file is missing or unreadable (the reason is logged).
    /// </summary>
    protected override IReadOnlyList<SceneText> Scenes(VideoRowViewModel row)
    {
        // A version kept as video only shows the copy of its render input the trim kept (0.1.76).
        var file = trimmer.InputFileOf(row.Folder);
        if (!File.Exists(file))
        {
            logger.LogInformation("A video has no kept render input; its narration is not shown scene by scene");
            return [];
        }

        try
        {
            var input = Core.Render.RenderInputBuilder.FromJson(File.ReadAllText(file));
            if (input is null)
            {
                logger.LogWarning("The kept render input of a video could not be read");
                return [];
            }

            return input.Scenes.Select(s => new SceneText(s.Number, text.Format("produced.scene", s.Number,
                s.DurationSeconds.ToString("0.0", text.Culture)), s.Visual, s.Caption)).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The kept render input of a video could not be read");
            return [];
        }
    }

    /// <summary>
    /// The quality report's lines (F11 + F14, 0.1.50): the mode and the reviewer, the frame rounds and why they ended with the findings left in the
    /// last one, the picture rounds, the character and the final critic's headings (below 4 marked "does not pass"). The findings and the critic's
    /// notes are the reviewer's own words.
    /// </summary>
    private string QualityText(QualityReport report)
    {
        var lines = new StringBuilder();
        lines.Append(text.Format("produced.quality.title", text["style.quality." + report.Mode.ToString().ToLowerInvariant()], report.Reviewer)).Append('\n');
        void Rounds(string key, List<QualityRound> rounds, string stop)
        {
            if (rounds.Count == 0 && stop.Length == 0)
            {
                return;
            }

            var repaired = rounds.SelectMany(r => r.Repaired).Distinct().Order().ToList();
            lines.Append(text.Format(key, rounds.Count, text.Has("produced.quality.stop." + stop) ? text["produced.quality.stop." + stop] : stop,
                repaired.Count == 0 ? text["produced.quality.none"] : string.Join(", ", repaired))).Append('\n');
            foreach (var finding in rounds.LastOrDefault()?.Findings ?? [])
            {
                lines.Append(text.Format("produced.quality.finding", finding.Scene,
                    text[finding.Severity == QualitySeverity.Blocker ? "produced.quality.blocker" : "produced.quality.polish"], finding.Problem)).Append('\n');
            }
        }

        Rounds("produced.quality.frames", report.Frames, report.FrameStop);
        Rounds("produced.quality.pictures", report.Pictures, report.PictureStop);
        if (report.Character.Length > 0)
        {
            lines.Append(text.Format("produced.quality.character", report.Character)).Append('\n');
        }

        if (report.CharacterMismatch.Count > 0)
        {
            lines.Append(text.Format("produced.quality.character_mismatch", string.Join(", ", report.CharacterMismatch))).Append('\n');
        }

        foreach (var score in report.Critic)
        {
            var key = "produced.quality.heading." + score.Heading.ToLowerInvariant().Replace(' ', '_');
            lines.Append(text.Format(score.Fails ? "produced.quality.critic_fails" : "produced.quality.critic", text.Has(key) ? text[key] : score.Heading,
                score.Score, score.Note)).Append('\n');
        }

        return lines.ToString();
    }

    /// <summary>The total line of the cost details: the video's own cost, with the concept share and the concept's AI edits when they are known.</summary>
    private string TotalText(decimal videoUsd, ConceptShareLine share, decimal editsUsd)
    {
        if (share.Kind == ConceptShareKind.Unknown)
        {
            return editsUsd > 0
                ? text.Format("produced.detail.total_unknown_edits", text.Usd(videoUsd + editsUsd), text.Usd(editsUsd))
                : text.Format("produced.detail.total_unknown", text.Usd(videoUsd));
        }

        var shareUsd = share.Known ? share.Usd : 0;
        if (editsUsd > 0)
        {
            return text.Format("produced.detail.total_edits", text.Usd(videoUsd + shareUsd + editsUsd), text.Usd(shareUsd), text.Usd(editsUsd),
                text.Usd(videoUsd));
        }

        return shareUsd > 0
            ? text.Format("produced.detail.total_share", text.Usd(videoUsd + shareUsd), text.Usd(shareUsd), text.Usd(videoUsd))
            : text.Format("produced.detail.total", text.Usd(videoUsd));
    }

    /// <summary>The concept share line of the cost details, with the run's numbers when the run is known.</summary>
    private string ShareText(ConceptShareLine share)
    {
        var amount = share.Kind switch
        {
            ConceptShareKind.Handwritten => text["produced.share.handwritten"],
            ConceptShareKind.FirstVersion => text["produced.share.first_version"],
            ConceptShareKind.Unknown => text["produced.share.unknown"],
            _ => text.Format("produced.share.amount", text.Usd(share.Usd), share.Usd == 0 ? text["produced.cost.free"]
                : share.Exact ? text["produced.exact"] : text["produced.estimated"]),
        };
        var math = share is { RunUsd: { } runUsd, Kept: > 0 } && share.Kind != ConceptShareKind.Handwritten
            ? " — " + text.Format("produced.share.math", share.Kept.Value, text.Usd(runUsd), text.Usd(VideoCostBreakdown.ConceptShare(runUsd, share.Kept.Value)))
            : string.Empty;
        return text["produced.cost.concepts"] + ": " + amount + math;
    }
}
