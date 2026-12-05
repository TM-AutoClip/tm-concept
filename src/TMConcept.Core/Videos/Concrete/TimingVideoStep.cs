using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// C · timing in C# after the clips and the images: a scene lasts as long as its clip (a silent one as long as its text takes to say; a
/// pause lengthens its scene). 0.1.45 (F7 + F8): the music is laid under the timed scenes and their changes move onto its beats; a library
/// track the concept chooses waits for the scene plan's music hints (the app's drawer), any other music is laid now.
/// </summary>
public sealed class TimingVideoStep(IVideoAssembler assembler, Styles.IStyleResolver styles, Plans.IPlanDrawer drawer, IJobShape shape) : IVideoStep
{
    /// <inheritdoc />
    public int Order => 400;

    /// <inheritdoc />
    public IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices) => [(VideoStepKind.Timing, 1)];

    /// <inheritdoc />
    public async Task RunAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var job = run.Job;
        var profile = job.Profile;
        var options = job.Options;
        run.Steps.Report(VideoStepKind.Timing, 0);
        var sources = run.Scenes.Select((s, i) => new RenderSceneSource(s.Visual, s.Narration, run.SceneImages.ElementAtOrDefault(i) ?? string.Empty,
            run.Clips.ElementAtOrDefault(i)?.DurationMs ?? VideoRemaker.SilentMs(s.Script, profile.ContentLanguage), s.Transition)).ToList();
        var input = RenderInputBuilder.Build(job.Concept.Title, profile.ContentLanguage, sources, run.Width, run.Height, 30,
            endHoldMs: styles.EndHoldMs(options.Settings, profile.ContentLanguage));
        run.Input = input;

        var planChooses = run.Music is { Automatic: true } && drawer.Draws(run.Engine.Dialect, options.Settings);
        if (!planChooses)
        {
            run.Music = await assembler.Music.SettleAsync(run.Music, options.Settings, input, run.Clips, run.Work, align: true, cancellationToken,
                    VideoMusicStep.Spender(run.Steps, run.Id), run.Steps.MusicReporter, run.MusicHint, run.Id)
                .ConfigureAwait(false);
        }

        // The plan and the code call get the clips, their spans and the image prompts; the music only when the scene plan chooses it.
        run.Context = new PlanContext(run.Clips.Select(c => c?.Spans).ToList(), run.ImagePrompts, null)
        {
            Music = planChooses ? run.Music : null,
            Clips = run.Clips,
            ContentKind = profile.ContentKind,
            TargetSeconds = shape.SecondsOf(new JobShapeSource(profile, job.Concept)),
        };
        run.Steps.Finish(VideoStepKind.Timing);
    }
}
