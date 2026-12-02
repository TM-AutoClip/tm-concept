namespace TMConcept.Desktop.Localization;

/// <summary>
/// Price lines shown next to the estimates and in the spending pill's tip: where the prices come from and their date (code layout 4, 0.1.87:
/// was the static <c>PriceInfo</c>; this month's spending moved to <see cref="Work.ISpendingReport"/>).
/// </summary>
public interface IPriceInfo
{
    /// <summary>"Prices: 2026-11-06 (built-in table) · OpenRouter: 2026-11-07".</summary>
    string Text();

    /// <summary>The date of the main price table (the built-in one or the repository's newer file); "-" when it has none.</summary>
    string Date();
}
