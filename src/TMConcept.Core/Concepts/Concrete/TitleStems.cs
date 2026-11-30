using TMConcept.Core.Profiles;
using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The meaningful words of a title as rough stems (pure helper, release 3: shared by the covered block's themes of
/// <see cref="PromptMemoryBuilder"/> and the interest themes of <see cref="Interest.InterestProfiler"/>, so both group titles the same way):
/// folded (<see cref="TurkishFold"/>), filler words of the language and of English left out, compared by their first
/// <see cref="StemLength"/> letters ("vikingler" and "viking" are one theme).
/// </summary>
public static class TitleStems
{
    /// <summary>Words shorter than this never name a theme.</summary>
    public const int WordMin = 3;

    /// <summary>Folded words are compared by this many first letters.</summary>
    public const int StemLength = 6;

    private static readonly char[] WordBreaks = [' ', ',', ':', ';', '—', '–', '-', '?', '!', '.', '\'', '’', '"', '(', ')', '/', '|'];

    /// <summary>The filler words of <paramref name="language"/> and the English ones, folded (titles often mix both).</summary>
    public static HashSet<string> StopWords(OutputLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return language.StopWords.Concat(ContentLanguages.EnglishStopWords).Select(TurkishFold.Fold).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>The stems of <paramref name="title"/>, each with the word's first spelling.</summary>
    public static Dictionary<string, string> Of(string title, HashSet<string> stop)
    {
        ArgumentNullException.ThrowIfNull(stop);
        var stems = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var word in (title ?? string.Empty).Split(WordBreaks, StringSplitOptions.RemoveEmptyEntries))
        {
            var folded = TurkishFold.Fold(word);
            if (folded.Length < WordMin || stop.Contains(folded) || folded.All(char.IsAsciiDigit))
            {
                continue;
            }

            stems.TryAdd(folded.Length > StemLength ? folded[..StemLength] : folded, word);
        }

        return stems;
    }
}
