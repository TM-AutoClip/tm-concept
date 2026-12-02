using System.Text;

namespace TMConcept.Core.Text;

/// <summary>
/// Agrees a suffix written after an apostrophe with how its stem is spoken ("Google'ın" is spoken "Gugılın", "TBMM'de" "te be me mede",
/// "1453'te" "bin dört yüz elli üçte"). Steps: (1) the buffer letter: after a spoken vowel a suffix that starts with a vowel gets "y" (the
/// genitive "-ın" gets "n"), after a spoken consonant a "y" or "n" the writer added for the written form is dropped; (2) the first d/t and
/// c/ç follow the last sound (voiceless → t, ç); (3) every a/e follows two-way harmony and every ı/i/u/ü four-way harmony with the vowel
/// before it (o/ö of "-yor" stay). <see cref="Attach"/> also softens the number word "dört" before a vowel ("dördü").
/// </summary>
public sealed class TurkishHarmony(ITurkishLetters letters) : ITurkishHarmony
{
    /// <summary>The suffix agreed with <paramref name="stem"/> (in lower case).</summary>
    public string Suffix(string stem, string suffix)
    {
        ArgumentNullException.ThrowIfNull(stem);
        ArgumentNullException.ThrowIfNull(suffix);
        if (suffix.Length == 0)
        {
            return suffix;
        }

        var lastLetter = letters.LastLetter(stem);
        var text = Buffer(letters.Lower(suffix), lastLetter is { } l && letters.IsVowel(l));
        var previousVowel = letters.LastVowel(stem) ?? 'e';
        var previousLetter = lastLetter ?? 'a';
        var builder = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (i == 0 && c is 'd' or 't')
            {
                c = letters.IsVoiceless(previousLetter) ? 't' : 'd';
            }
            else if (i == 0 && c is 'c' or 'ç')
            {
                c = letters.IsVoiceless(previousLetter) ? 'ç' : 'c';
            }
            else if (c is 'a' or 'e')
            {
                c = letters.TwoWay(previousVowel);
            }
            else if (c is 'ı' or 'i' or 'u' or 'ü')
            {
                c = letters.FourWay(previousVowel);
            }

            if (letters.IsVowel(c))
            {
                previousVowel = c;
            }

            previousLetter = c;
            builder.Append(c);
        }

        return builder.ToString();
    }

    /// <summary>The stem with the agreed suffix joined to it (no apostrophe): "Gugıl" + "'ın" → "Gugılın", "dört" + "ü" → "dördü".</summary>
    public string Attach(string stem, string suffix)
    {
        ArgumentNullException.ThrowIfNull(stem);
        ArgumentNullException.ThrowIfNull(suffix);
        if (suffix.Length == 0)
        {
            return stem;
        }

        var agreed = Suffix(stem, suffix);
        if (agreed.Length > 0 && letters.IsVowel(agreed[0]) && letters.Lower(stem).EndsWith("dört", StringComparison.Ordinal)
            && (stem.Length == 4 || !char.IsLetter(stem[^5])))
        {
            stem = stem[..^1] + "d";
        }

        return stem + agreed;
    }

    private string Buffer(string suffix, bool stemEndsWithVowel)
    {
        if (stemEndsWithVowel)
        {
            if (!letters.IsVowel(suffix[0]))
            {
                return suffix;
            }

            // The genitive (-ın/-in/-un/-ün) takes "n", the others (dative, accusative) take "y".
            return (suffix.Length == 2 && suffix[1] == 'n' ? "n" : "y") + suffix;
        }

        if (suffix.Length > 1 && suffix[0] == 'y' && letters.IsVowel(suffix[1]))
        {
            return suffix[1..];
        }

        return suffix.Length > 2 && suffix[0] == 'n' && letters.IsVowel(suffix[1]) && suffix[2] == 'n' ? suffix[1..] : suffix;
    }
}
