namespace TMConcept.Core.Videos;

/// <summary>
/// F11 (0.1.50): the template's quality mode reviews the rendered video (Careful: repairs it in rounds; <see cref="QualityStep"/>); Fast and a
/// video without a reviewer do nothing. The rendered video's warnings are gathered here, the review's too when it ran.
/// </summary>
public sealed class QualityVideoStep(IQualityStep quality, IQualityRules qualityRules) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 700;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return choices.QualityOn ? [(VideoStepKind.Quality, 6)] : [];
    }

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var job = run.Job;
        var rendered = run.Rendered ?? throw new InvalidOperationException("The quality check runs after the render.");
        var context = run.Context ?? throw new InvalidOperationException("The quality check runs after the timing.");
        rendered = await quality.AfterRenderAsync(new RenderQualityJob(run.Reviewer, job.CodeModel, run.Engine, job.Options, rendered, run.Work, context.Spans,
            context.ImagePrompts, run.Steps, run.Id, run.Report, context.ContentKind, context.TargetSeconds), cancellationToken).ConfigureAwait(false);
        run.Rendered = rendered;
        run.Music = rendered.Music ?? run.Music;
        run.Warnings.AddRange(rendered.Warnings());
        run.Reviewed = run.Reviewer is not null && qualityRules.Reviews(job.Options.Settings);
        if (run.Reviewed)
        {
            run.Warnings.AddRange(qualityRules.Warnings(run.Report));
        }
    }
}
