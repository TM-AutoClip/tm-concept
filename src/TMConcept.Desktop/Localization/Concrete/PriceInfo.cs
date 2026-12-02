using TMConcept.Core.Models;

namespace TMConcept.Desktop.Localization;

/// <summary>
/// Price lines shown next to the estimates (since 0.1.6 Settings has nothing about models): where the prices come from and their date. The
/// month's spending, which the spending pill of the main window shows (<see cref="Work.SpendingMeter"/>), is <see cref="Work.ISpendingReport"/>.
/// </summary>
public sealed class PriceInfo(IModelCatalog catalog, IAppText text) : IPriceInfo
{
    /// <inheritdoc />
    public string Text()
    {
        var main = MainTable();
        var line = text.Format("models.prices", Date(), text["models.prices." + main.Source]);
        if (catalog.Prices.FirstOrDefault(t => t.Source == PriceSources.OpenRouter) is { } openRouter)
        {
            line += " · " + text.Format("models.prices.openrouter_date", openRouter.PricedOn);
        }

        return line;
    }

    /// <inheritdoc />
    public string Date()
    {
        var main = MainTable();
        return main.PricedOn.Length > 0 ? main.PricedOn : "-";
    }

    private PriceTable MainTable() => catalog.Prices.LastOrDefault(t => t.Source != PriceSources.OpenRouter) ?? catalog.Prices[0];
}
