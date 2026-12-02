namespace TMConcept.Desktop.Localization;

/// <summary>The read side of <see cref="Spending"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface ISpending
{
    /// <summary>See <see cref="Spending.TotalUsd"/>.</summary>
    decimal TotalUsd { get; }

    /// <summary>See <see cref="Spending.Breakdown"/>.</summary>
    string Breakdown { get; }
}
