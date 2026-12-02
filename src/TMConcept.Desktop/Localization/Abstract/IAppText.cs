using System.Globalization;
using TMConcept.Core.Localization;

namespace TMConcept.Desktop.Localization;

/// <summary>
/// The interface texts of the desktop app (code layout 4, 0.1.87: the 89 places that took the concrete <see cref="Localizer"/> read the texts
/// through this contract, so the texts can come from anywhere a test or a later version wants). <see cref="ILocalizer"/> is what Core may
/// read; the app also switches the language and shows prices and sizes in its culture.
/// </summary>
public interface IAppText : ILocalizer
{
    /// <summary>Raised after the language changed.</summary>
    event EventHandler? LanguageChanged;

    /// <summary>Culture of the current language (dates, numbers).</summary>
    CultureInfo Culture { get; }

    /// <summary>Every key with its text in the current language (English where missing).</summary>
    IReadOnlyDictionary<string, string> Strings { get; }

    /// <summary>Whether <paramref name="key"/> has a text (in English at least).</summary>
    bool Has(string key);

    /// <summary>Switches the language (unknown codes mean English).</summary>
    void Use(string? language);

    /// <summary>The language matching the operating system (Turkish system → tr, otherwise en; on Linux from LANG).</summary>
    string SystemLanguage();

    /// <summary>A US dollar amount in the current culture (two decimals, three below one cent).</summary>
    string Usd(decimal amount);
}
