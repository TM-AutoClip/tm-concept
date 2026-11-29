namespace TMConcept.Core.Videos;

/// <summary>
/// One step of a video's first make (S5 of the code layout report, B19, 29 Nov 2026: before, <see cref="VideoPipeline"/> was one fixed
/// method with a static list of step names and weights). The steps come from DI and run by <see cref="Order"/> on one <see cref="VideoRun"/>;
/// each reads what the steps before it left there and adds its own. A new step (the main music, sound effects, transitions) is a new class:
/// its rows on the screen and their weights come with it.
/// </summary>
public interface IVideoStep
{
    /// <summary>The steps run in this order (lowest first).</summary>
    int Order { get; }

    /// <summary>
    /// The screen rows this step reports, with their weight in the run's share, for a run with <paramref name="choices"/>; empty when the run
    /// does not do it (a narration step without a voice) or when it reports under another step's row (the plan review under the images).
    /// </summary>
    IReadOnlyList<(VideoStepKind Step, double Weight)> Rows(VideoStepChoices choices);

    /// <summary>Does the step (nothing when the run does not need it).</summary>
    Task RunAsync(VideoRun run, CancellationToken cancellationToken);
}
