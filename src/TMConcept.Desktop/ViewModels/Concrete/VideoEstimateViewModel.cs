using TMConcept.Core.Concepts;
using TMConcept.Core.Engines;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoEstimate" />
public sealed class VideoEstimateViewModel(IConceptStore concepts, IEnumerable<IVideoEngine> engines, IVideoCostEstimator estimator,
    IVideoSettingsProvider settings, IAppText text, Core.Covers.ICoverSwitch cover) : VideoEstimateViewModelBase
{
    private readonly IReadOnlyList<IVideoEngine> _engines = engines.ToList();

    /// <inheritdoc />
    protected override async Task EstimateAsync(Profile profile, IReadOnlyList<QueueRowViewModel> rows, IModelChoices models)
    {
        if (models.Model(PipelineSteps.VideoCode) is not { } code)
        {
            Line = text["video.estimate.none"];
            return;
        }

        // One read for every queued concept with its text (0.1.82, B3c; it was one read per row), in the queue's order.
        var texts = (await concepts.ListAsync(profile.Id, [ConceptStatus.Queued], true, CancellationToken.None).ConfigureAwait(true)).ToDictionary(c => c.Id);
        var queued = rows.Select(r => texts.GetValueOrDefault(r.Item.ConceptId)).OfType<Concept>().ToList();

        var engine = _engines.FirstOrDefault(e => e.Kind == models.Row(PipelineSteps.VideoCode)?.Engine?.Kind);
        var reviewer = models.Model(PipelineSteps.QualityCheck);
        var preview = settings.Preview().Settings;

        // Plan 0.1.94: with "Kapak da üret" on and both cover models chosen, every video's cover is counted (one without the other makes none).
        var (coverText, coverImage) = (models.Model(PipelineSteps.CoverText), models.Model(PipelineSteps.CoverImage));
        var covered = cover.On && coverText is not null && coverImage is not null;
        var estimate = estimator.Estimate(queued, profile, engine, code, models.Model(PipelineSteps.Images), models.Model(PipelineSteps.Speech),
            preview?.Subtitles ?? true, preview, reviewer, covered ? coverText : null, covered ? coverImage : null);
        Line = text.Format("concepts.estimate.tiny", text.Usd(estimate.MinUsd), text.Usd(estimate.MaxUsd));
        var tip = text.Format("video.estimate", queued.Count, text.Usd(estimate.MinUsd), text.Usd(estimate.MaxUsd));

        // F11 + F14 (0.1.50): the quality mode's own lines (the reviewer, the critic, the worst case of the careful mode's repairs).
        foreach (var line in estimator.QualityLines(queued, profile, engine, code, models.Model(PipelineSteps.Images), reviewer, preview?.Subtitles ?? true,
            preview))
        {
            tip += "\n" + text.Format("video.estimate.quality_line", text["produced.cost." + line.Step], text.Usd(line.Cost.MinUsd),
                text.Usd(line.Cost.MaxUsd));
        }

        Tip = covered ? tip + "\n" + text["video.estimate.cover"] : tip;
    }
}
