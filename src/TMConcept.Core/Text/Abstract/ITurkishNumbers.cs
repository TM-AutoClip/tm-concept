using System.Globalization;

namespace TMConcept.Core.Text;

/// <summary>The contract of <see cref="TurkishNumbers"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface ITurkishNumbers
{
    /// <summary>The words of a number.</summary>
    string Cardinal(long value);

    /// <summary>The words of a run of digits (leading zeros one by one; a very long run digit by digit). Not digits: returned as it is.</summary>
    string Cardinal(string digits);

    /// <summary>A decimal number: "3" + "5" + "virgül" → "üç virgül beş" (the fraction is read as a number after its leading zeros).</summary>
    string Decimal(string integerDigits, string fractionDigits, string separator);

    /// <summary>The ordinal words of a number ("3" → "üçüncü").</summary>
    string Ordinal(long value);

    /// <summary>The ordinal of number words: only the last word changes ("yirmi dört" → "yirmi dördüncü").</summary>
    string OrdinalOf(string cardinal);
}
