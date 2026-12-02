namespace TMConcept.Desktop.Work;

/// <summary>What <see cref="SpendingMeter"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface ISpendingMeter
{
    /// <summary>The month, the live part or the breakdown changed.</summary>
    event EventHandler? Changed;

    /// <summary>This month's total (every profile) as of the last read.</summary>
    decimal MonthUsd { get; }

    /// <summary>What the running works have spent so far (0 when none runs or none paid yet).</summary>
    decimal LiveUsd { get; }

    /// <summary>The month's parts in the current language ("anthropic 0.80 $ · videos 0.40 $"); empty when nothing was paid.</summary>
    string Breakdown { get; }

    /// <summary>Sets what <paramref name="owner"/>'s running work has spent so far (replaces its earlier value).</summary>
    void Live(object owner, decimal usd);

    /// <summary><paramref name="owner"/>'s work ended (its run is saved): its live part leaves and the month is read again.</summary>
    Task EndAsync(object owner);

    /// <summary>
    /// Reads this month's total and parts again. A read that fails (the database is not open yet) keeps the last values and is logged; when
    /// reads overlap, only the newest one is shown.
    /// </summary>
    Task RefreshAsync();
}
