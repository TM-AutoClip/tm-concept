using System.Globalization;

namespace TMConcept.Core.Text;

/// <summary>The contract of <see cref="TurkishLetters"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface ITurkishLetters
{
    /// <summary>Turkish lower case ("I" → "ı", "İ" → "i").</summary>
    string Lower(string text);

    /// <summary>Turkish upper case ("i" → "İ", "ı" → "I").</summary>
    string Upper(string text);

    /// <summary>The first letter in upper case, the rest as it is ("ikinci" → "İkinci").</summary>
    string Capitalize(string text);

    /// <summary>A capital first letter and the rest in lower case ("NATO" → "Nato").</summary>
    string Title(string text);

    /// <summary>Whether a lower case letter is a Turkish vowel (circumflex vowels too).</summary>
    bool IsVowel(char c);

    /// <summary>Whether a lower case vowel is a back vowel (a, ı, o, u).</summary>
    bool IsBackVowel(char c);

    /// <summary>Whether a lower case letter is a voiceless consonant (f, s, t, k, ç, ş, h, p).</summary>
    bool IsVoiceless(char c);

    /// <summary>The last vowel of the text in lower case (circumflex dropped); null when it has none.</summary>
    char? LastVowel(string text);

    /// <summary>The last letter of the text in lower case (circumflex dropped); null when it has none.</summary>
    char? LastLetter(string text);

    /// <summary>Two-way harmony: "a" after a back vowel, "e" after a front one.</summary>
    char TwoWay(char previousVowel);

    /// <summary>Four-way harmony: a/ı → ı, e/i → i, o/u → u, ö/ü → ü.</summary>
    char FourWay(char previousVowel);
}
