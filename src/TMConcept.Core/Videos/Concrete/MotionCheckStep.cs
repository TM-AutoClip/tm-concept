using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;

namespace TMConcept.Core.Videos;

/// <summary>
/// The motion check of the finished video (F3, 0.1.41; <see cref="MotionCheck"/>; a version folder step, 0.1.88): every frame read small and
/// grey by the app's ffmpeg, the findings logged with their times, a frame strip of each (at most <see cref="MotionCheckLimits.MaxStrips"/>)
/// written into the version's <see cref="VideoFolders.Checks"/> folder; the warning codes found go to the record (yellow, the video is kept).
/// A check that cannot run (no ffmpeg, an unreadable file) is logged and skipped: it never fails a video. No model is called.
/// </summary>
public sealed class MotionCheckStep(IMotionFrames motion, IRunFolders folders, ILogger<MotionCheckStep> logger) : IAssemblyStep
{
    /// <inheritdoc />
    public async Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var input = assembly.Save.Input;
        var video = assembly.Output;

        // The strips belong to this video only: an existing folder's older strips would show findings it does not have.
        var checks = Path.Combine(assembly.Folder, VideoFolders.Checks);
        folders.TryDelete(checks);
        IReadOnlyList<MotionFinding> findings;
        try
        {
            var series = await motion.ReadAsync(video, input.Fps, assembly.Save.Work, cancellationToken).ConfigureAwait(false);
            if (series is null)
            {
                return;
            }

            findings = MotionCheck.Find(series, MotionCheck.Expect(input));
            logger.LogInformation("Motion check: {Frames} frames, {Count} findings", series.Count, findings.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogInformation("The motion check was skipped ({Error})", ex.Message);
            return;
        }

        if (findings.Count == 0)
        {
            return;
        }

        // Logged for the file only: the activity panel gets the warnings in the user's language from the codes (the video page).
        logger.LogWarning(Activity.LogEvents.OnScreen, "Motion check findings: {Findings}", string.Join(" · ", findings));
        foreach (var finding in findings.Take(MotionCheckLimits.MaxStrips))
        {
            try
            {
                await motion.StripAsync(video, finding.StripAt, finding.StripSeconds, input.Fps, Path.Combine(checks, finding.StripName), cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogInformation("The frame strip of {Finding} was not written ({Error})", finding, ex.Message);
            }
        }

        assembly.Warnings.AddRange(findings.Select(f => f.Code).Distinct());
    }
}
