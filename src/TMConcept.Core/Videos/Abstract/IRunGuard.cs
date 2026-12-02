using TMConcept.Core.Models;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Videos;

/// <summary>
/// The failure handling every video run shares (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>).
/// </summary>
public interface IRunGuard
{
    /// <summary>
    /// Runs <paramref name="body"/>: a failure or a cancel removes what the run wrote, keeps what it paid as a run and goes up as a
    /// <see cref="VideoException"/> with its code and what was spent (a cancel goes up as it is).
    /// </summary>
    Task<VideoRecord> GuardAsync(Guid profileId, ResolvedModel? payer, string work, VersionTarget target, IVideoStepProgress steps,
        System.Diagnostics.Stopwatch watch, Func<Task<VideoRecord>> body);

    /// <summary>Keeps what a failed or canceled run paid as a run of its own (nothing when it paid nothing).</summary>
    Task KeepLostAsync(Guid profileId, ResolvedModel? model, IReadOnlyList<VideoCost> spent, string code, RunStatus status, TimeSpan elapsed);
}
