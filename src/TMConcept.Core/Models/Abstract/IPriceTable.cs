namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="PriceTable"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IPriceTable
{
    /// <summary>Format version of the file (<see cref="CurrentSchema"/>).</summary>
    int Schema { get; }

    /// <summary>Source (<see cref="PriceSources"/>; not part of the file, set when it is read).</summary>
    string Source { get; }

    /// <summary>Date of the prices (ISO, yyyy-MM-dd).</summary>
    string PricedOn { get; }

    /// <summary>Prices.</summary>
    List<ModelPrice> Models { get; }
}
