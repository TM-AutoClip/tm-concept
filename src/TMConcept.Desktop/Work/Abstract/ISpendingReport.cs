using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Work;

/// <summary>
/// This month's spending of every profile (code layout 4, 0.1.87, B26 of the code layout report: it was <c>PriceInfo.SpendingAsync</c>, a
/// static of the localization folder that queried three stores): the total and its parts per provider, the made videos and the failed videos.
/// </summary>
public interface ISpendingReport
{
    /// <summary>The month's spending as of now.</summary>
    Task<Spending> MonthAsync(CancellationToken cancellationToken);
}
