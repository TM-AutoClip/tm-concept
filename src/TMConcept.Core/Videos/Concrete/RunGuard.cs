using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Videos;

/// <summary>
/// The failure handling every video run shares (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>): a failure or a
/// cancel removes what the run wrote (<see cref="IRunFolders.CleanFailed"/>), keeps what it paid as a run (<see cref="KeepLostAsync"/>, under
/// the payer's provider) and goes up as a <see cref="VideoException"/> with its code and what was spent (a cancel goes up as it is).
/// </summary>
public sealed class RunGuard(IRunStore runs, TimeProvider clock, IRunFolders folders, ILogger<RunGuard> logger) : IRunGuard
{
    /// <inheritdoc />
    public async Task<VideoRecord> GuardAsync(Guid profileId, ResolvedModel? payer, string work, VersionTarget target, IVideoStepProgress steps,
        System.Diagnostics.Stopwatch watch, Func<Task<VideoRecord>> body)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(watch);
        ArgumentNullException.ThrowIfNull(body);
        try
        {
            return await body().ConfigureAwait(false);
        }
        catch (VideoException ex)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "Video failed ({Code}): {Message}", ex.Code, ex.Message);
            folders.CleanFailed(work, target);
            await KeepLostAsync(profileId, payer, steps.Spent, ex.Code, RunStatus.Failed, watch.Elapsed).ConfigureAwait(false);
            throw new VideoException(ex.Message, ex) { Code = ex.Code, SpentUsd = steps.SpentUsd };
        }
        catch (Providers.ProviderException ex)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "Video failed: provider error ({Code}, request {RequestId}) after {Usd} USD", ex.Code, ex.RequestId.Length > 0 ? ex.RequestId : "-",
                steps.SpentUsd);
            folders.CleanFailed(work, target);
            await KeepLostAsync(profileId, payer, steps.Spent, VideoException.ProviderPrefix + ex.Code, RunStatus.Failed, watch.Elapsed).ConfigureAwait(false);
            throw new VideoException(ex.Message, ex) { Code = VideoException.ProviderPrefix + ex.Code, SpentUsd = steps.SpentUsd };
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Video canceled after {Usd} USD were spent", steps.SpentUsd);
            folders.CleanFailed(work, target);
            await KeepLostAsync(profileId, payer, steps.Spent, "canceled", RunStatus.Canceled, watch.Elapsed).ConfigureAwait(false);
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(Activity.LogEvents.OnScreen, ex, "Video failed: a file could not be written");
            folders.CleanFailed(work, target);
            await KeepLostAsync(profileId, payer, steps.Spent, "files", RunStatus.Failed, watch.Elapsed).ConfigureAwait(false);
            throw new VideoException("A file could not be written: " + ex.Message, ex) { Code = "files", SpentUsd = steps.SpentUsd };
        }
    }

    /// <inheritdoc />
    /// <remarks>A failure to write it is logged and does not hide the run's own failure.</remarks>
    public async Task KeepLostAsync(Guid profileId, ResolvedModel? model, IReadOnlyList<VideoCost> spent, string code, RunStatus status, TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(spent);
        var usd = spent.Sum(c => c.Usd);
        if (usd <= 0)
        {
            return;
        }

        try
        {
            var now = clock.GetUtcNow();
            await runs.AddAsync(new Run
            {
                ProfileId = profileId,
                Kind = RunKind.FailedVideo,
                Provider = model?.Model.Provider ?? string.Empty,
                Model = model?.Model.Id ?? string.Empty,
                KeyLabel = model?.Key.Label ?? string.Empty,
                Requested = 1,
                ActualUsd = usd,
                CostExact = spent.All(c => c.Exact),
                StartedAtUtc = now - elapsed,
                FinishedAtUtc = now,
                Status = status,
                Error = code,
            }, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "What the failed video paid ({Usd} USD) could not be kept", usd);
        }
    }
}
