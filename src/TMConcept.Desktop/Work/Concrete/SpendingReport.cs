using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Work;

/// <summary>
/// This month's spending from the runs (concept runs per provider, and what failed videos paid; no limits or balances) and the videos of every
/// profile (code layout 4, 0.1.87: the former static <c>PriceInfo.SpendingAsync</c>, unchanged).
/// </summary>
public sealed class SpendingReport(IRunStore runs, IProfileStore profiles, IVideoStore videos, TimeProvider clock, IAppText text) : ISpendingReport
{
    /// <inheritdoc />
    public async Task<Spending> MonthAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var month = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var list = await runs.ListAsync(month, cancellationToken).ConfigureAwait(true);
        // What failed videos paid is a part of its own (its narration, images and code may come from several providers).
        var parts = list.Where(r => r.Kind != RunKind.FailedVideo).GroupBy(r => r.Provider).Where(g => g.Key.Length > 0 && g.Sum(r => r.ActualUsd) > 0)
            .Select(g => g.Key + " " + text.Usd(g.Sum(r => r.ActualUsd))).ToList();
        var lost = list.Where(r => r.Kind == RunKind.FailedVideo).Sum(r => r.ActualUsd);
        decimal made = 0;
        foreach (var profile in await profiles.ListAsync(cancellationToken).ConfigureAwait(true))
        {
            made += (await videos.ListAsync(profile.Id, cancellationToken).ConfigureAwait(true)).Where(v => v.CreatedAtUtc >= month).Sum(v => v.TotalUsd);
        }

        if (made > 0)
        {
            parts.Add(text.Format("models.spending.videos", text.Usd(made)));
        }

        if (lost > 0)
        {
            parts.Add(text.Format("models.spending.failed", text.Usd(lost)));
        }

        return new Spending(list.Sum(r => r.ActualUsd) + made, string.Join(" · ", parts));
    }
}
