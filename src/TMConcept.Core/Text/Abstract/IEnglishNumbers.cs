using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TMConcept.Core.Text;

/// <summary>The contract of <see cref="EnglishNumbers"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IEnglishNumbers
{
    /// <summary>The text with every number spelled out and "%" read as "percent".</summary>
    string Spell(string text);

    /// <summary>One number ("1,500", "3.5", "007").</summary>
    string Read(string number);

    /// <summary>A whole number in words.</summary>
    string Words(long value);
}
