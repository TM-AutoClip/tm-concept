using TMConcept.Core.Chat;
using TMConcept.Core.Music;

namespace TMConcept.Core.Videos;

/// <summary>The progress and spending of one video run, step by step (code layout: the steps report through this contract).</summary>
public interface IVideoStepProgress
{
    /// <summary>The steps this run does, in order.</summary>
    IReadOnlyList<VideoStepKind> Plan { get; }

    /// <summary>Every cost line paid so far (a copy).</summary>
    IReadOnlyList<VideoCost> Spent { get; }

    /// <summary>What the run has paid so far.</summary>
    decimal SpentUsd { get; }

    /// <summary>A share 0–1 inside <paramref name="step"/>, with the engine's line or the scenes done of all (narration, images).</summary>
    void Report(VideoStepKind step, double inside, string detail = "", int done = 0, int total = 0);

    /// <summary>The step is done; the next step of the plan runs now (none after the last one).</summary>
    void Finish(VideoStepKind step);

    /// <summary>A paid call (or part of one): counted in the run's cost and reported at once.</summary>
    void Spend(VideoCost cost);

    /// <summary>The code call's progress (sent, thinking, writing with about how many tokens), reported with the running step.</summary>
    void Call(ChatProgress progress);

    /// <summary>
    /// The music model's progress while it makes the video's music (0.1.61), reported with the running step (the timing, or the step the
    /// scene plan's music is laid in); a new step clears it.
    /// </summary>
    void Music(MusicProgress progress);

    /// <summary>Where the music model reports to (<see cref="Music"/>; the generator's lines come from the process reader's thread).</summary>
    IProgress<MusicProgress> MusicReporter { get; }
}
