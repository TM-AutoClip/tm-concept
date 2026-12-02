using System.Globalization;
using TMConcept.Core.Models;
using TMConcept.Providers.Catalog;

namespace TMConcept.Providers.Pricing;

/// <summary>
/// The checks every downloaded price table goes through, wherever it came from (0.1.83: the common part of <see cref="PriceCheck"/>): the
/// schema, the date, the models list and every entry within <see cref="PriceLimits"/> and near the built-in price. Reading a source is the
/// subclass's.
/// </summary>
public abstract class PriceCheckBase : IPriceCheck
{
    /// <inheritdoc />
    public abstract PriceTable? ReadFile(string json, IModelCatalog builtIn, DateTimeOffset now, out string problem, out int dropped);

    /// <inheritdoc />
    public abstract PriceTable? ReadOpenRouter(string json, IModelCatalog builtIn, DateTimeOffset now, out string problem, out int dropped);

    /// <summary>
    /// The checks of a table (downloaded, or the last good copy read again at start): the schema, the date (not in the future, not older
    /// than the app's built-in table: an app newer than the copy would get old prices back), a models list, and every entry
    /// (<see cref="Sane"/>; a broken entry is dropped). Null (with <paramref name="problem"/>) when the table is refused as a whole.
    /// </summary>
    public PriceTable? Check(PriceTable table, string source, IModelCatalog builtIn, DateTimeOffset now, out string problem, out int dropped)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(builtIn);
        dropped = 0;
        if (table.Schema != PriceTable.CurrentSchema)
        {
            problem = string.Create(CultureInfo.InvariantCulture, $"schema {table.Schema}, this app reads {PriceTable.CurrentSchema}");
            return null;
        }

        if (!DateOnly.TryParseExact(table.PricedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date > DateOnly.FromDateTime(now.UtcDateTime).AddDays(PriceLimits.FutureDays))
        {
            problem = "bad date '" + Short(table.PricedOn) + "'";
            return null;
        }

        if (string.CompareOrdinal(table.PricedOn, builtIn.Prices[0].PricedOn) < 0)
        {
            problem = "older than the built-in table (" + table.PricedOn + ")";
            return null;
        }

        if (table.Models is null)
        {
            problem = "no models list";
            return null;
        }

        var kept = new List<ModelPrice>();
        foreach (var price in table.Models)
        {
            if (price is not null && Sane(price, builtIn))
            {
                kept.Add(price);
            }
            else
            {
                dropped++;
            }
        }

        problem = string.Empty;
        return new PriceTable { Schema = table.Schema, Source = source, PricedOn = table.PricedOn, Models = kept };
    }

    /// <summary>Whether an entry names a known online model and every value is in range and near its built-in price.</summary>
    public bool Sane(ModelPrice price, IModelCatalog builtIn)
    {
        ArgumentNullException.ThrowIfNull(price);
        ArgumentNullException.ThrowIfNull(builtIn);
        // Compared with the app's own price, not with the one in use: a downloaded price cannot move the limit day after day. A model that
        // runs here is free and has no price to download (the catalog model's own "runs here", 0.1.83 review: no branch on the origin).
        if (price.Provider is null || price.Id is null || builtIn.BuiltIn(price.Provider, price.Id) is not { } model || model.RunsHere)
        {
            return false;
        }

        return Fits(price.InputUsd, model.InputUsd, PriceLimits.MaxTokenUsd) && Fits(price.OutputUsd, model.OutputUsd, PriceLimits.MaxTokenUsd)
            && Fits(price.CacheReadUsd, model.CacheReadUsd, PriceLimits.MaxTokenUsd) && Fits(price.CacheWriteUsd, model.CacheWriteUsd, PriceLimits.MaxTokenUsd)
            && Fits(price.LongInputUsd, model.LongInputUsd, PriceLimits.MaxTokenUsd) && Fits(price.LongOutputUsd, model.LongOutputUsd, PriceLimits.MaxTokenUsd)
            && Fits(price.ImageUsd, model.ImageUsd, PriceLimits.MaxImageUsd)
            && Fits(price.SpeechUsdPerMillionCharacters, model.SpeechUsdPerMillionCharacters, PriceLimits.MaxSpeechUsd)
            && Fits(price.MusicUsdPerPiece, model.MusicUsdPerPiece, PriceLimits.MaxImageUsd)
            && Fits(price.MusicUsdPerMinute, model.MusicUsdPerMinute, PriceLimits.MaxImageUsd);
    }

    private static string Short(string? text)
    {
        var value = text ?? string.Empty;
        return value.Length <= 20 ? value : value[..20];
    }

    private static bool Fits(decimal? value, decimal builtIn, decimal max)
    {
        if (value is not { } price)
        {
            return true;
        }

        if (price < 0 || price > max)
        {
            return false;
        }

        // Near the built-in price: a zero on either side cannot be compared (a new cache price, a model that became free).
        return price == 0 || builtIn == 0 || (price <= builtIn * PriceLimits.MaxChange && price * PriceLimits.MaxChange >= builtIn);
    }
}
