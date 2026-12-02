using TMConcept.Core.Models;

namespace TMConcept.Providers.Pricing;

/// <summary>
/// Reads and checks downloaded prices (untrusted input; 0.1.83: a service, before a static class): the repository's prices file and
/// OpenRouter's models list. A price is kept only for a built-in online model and only within sane bounds of its built-in price.
/// </summary>
public interface IPriceCheck
{
    /// <summary>The prices of the repository's prices file; null with <paramref name="problem"/> when the file cannot be used.</summary>
    PriceTable? ReadFile(string json, IModelCatalog builtIn, DateTimeOffset now, out string problem, out int dropped);

    /// <summary>The prices of a saved table that passed the checks; null with <paramref name="problem"/> when it cannot be used.</summary>
    PriceTable? Check(PriceTable table, string source, IModelCatalog builtIn, DateTimeOffset now, out string problem, out int dropped);

    /// <summary>The prices of OpenRouter's models list; null with <paramref name="problem"/> when it cannot be used.</summary>
    PriceTable? ReadOpenRouter(string json, IModelCatalog builtIn, DateTimeOffset now, out string problem, out int dropped);

    /// <summary>Whether <paramref name="price"/> belongs to a built-in online model and stays within the sane bounds of its price.</summary>
    bool Sane(ModelPrice price, IModelCatalog builtIn);
}
