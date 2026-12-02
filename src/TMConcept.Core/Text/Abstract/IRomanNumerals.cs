using System.Text.RegularExpressions;

namespace TMConcept.Core.Text;

/// <summary>The contract of <see cref="RomanNumerals"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IRomanNumerals
{
    /// <summary>The value of a well-formed Roman numeral in capitals.</summary>
    bool TryParse(string text, out int value);
}
