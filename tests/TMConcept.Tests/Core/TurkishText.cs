using TMConcept.Core.Pronunciation;
using TMConcept.Core.Text;

namespace TMConcept.Tests.Core;

/// <summary>
/// The Turkish text services as the app's container joins them (0.1.86, code layout 3: the letter, harmony, number and Roman numeral helpers
/// became services; the tests build the speech text normalizer from the real ones).
/// </summary>
internal static class TurkishText
{
    /// <summary>The normalizer of Turkish speech text with the real letter, harmony, number and Roman numeral services.</summary>
    public static TurkishSpeechTextNormalizer Normalizer()
    {
        var letters = new TurkishLetters();
        return new TurkishSpeechTextNormalizer(letters, new TurkishHarmony(letters), new TurkishNumbers(letters), new RomanNumerals());
    }
}
