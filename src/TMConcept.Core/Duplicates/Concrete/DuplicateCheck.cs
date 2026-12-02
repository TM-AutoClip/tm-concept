using System.Globalization;
using System.Text.RegularExpressions;
using TMConcept.Core.Profiles;
using TMConcept.Core.Text;

namespace TMConcept.Core.Duplicates;

/// <summary>
/// Local, model-free duplicate check (layer 2 of the duplicate prevention; the history list in the prompt is layer 1). Every new concept is
/// compared with the whole history of the profile (new, approved, produced and trashed concepts; permanently deleted ones are gone) and with
/// the concepts accepted before it in the same batch, so an idea that comes twice in one answer is dropped the second time.
/// <list type="bullet">
/// <item>Similarity: average of the title word-set Jaccard and the title letter-trigram Dice (Turkish folded, filler words dropped, the part
/// marker removed), mixed with the summary words when both summaries are long enough. Filler words are those of the profile's output language
/// (with the English ones); part words of every output language are recognised ("Teil 3", "Parte 2", "Часть 4").</item>
/// <item>Series rule: the same subject with different part numbers ("… — Part 2" vs "… — Part 3") is a continuation, not a duplicate.</item>
/// </list>
/// </summary>
public sealed partial class DuplicateCheck : IDuplicateCheck
{
    // 0.1.88: was the static class DuplicateThresholds, used only here. Thresholds of the local duplicate check (not measured on real lists yet;
    // tuned later). Text similarity = average of the word-set Jaccard and the letter-trigram Dice of the titles, mixed with the summary words.
    /// <summary>At or above: the same concept (dropped).</summary>
    private const double Duplicate = 0.82;

    /// <summary>At or above: similar (badge).</summary>
    private const double Similar = 0.60;

    /// <summary>Two series names this close (trigram Dice) are the same series.</summary>
    private const double SameSeries = 0.80;

    /// <summary>Weight of the summary words when both summaries are long enough.</summary>
    private const double SummaryWeight = 0.3;

    /// <summary>Semantic check (embeddings): cosine at or above = duplicate.</summary>
    private const double SemanticDuplicate = 0.90;

    /// <summary>Semantic check (embeddings): cosine at or above = similar.</summary>
    private const double SemanticSimilar = 0.82;

    // Filler words per output language (its own and the English ones), folded once.
    private static readonly Dictionary<string, HashSet<string>> Fillers = ContentLanguages.Definitions.ToDictionary(d => d.Code,
        d => d.StopWords.Concat(ContentLanguages.EnglishStopWords).Select(TurkishFold.Fold).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);

    // An unknown or missing language: the filler words of every language.
    private static readonly HashSet<string> AnyFiller = Fillers.Values.SelectMany(f => f).ToHashSet(StringComparer.Ordinal);

    /// <summary>Features of a concept written in <paramref name="language"/> (null: any output language).</summary>
    public DuplicateFeatures Features(DuplicateSubject subject, string? language = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        var (baseTitle, part) = SplitPart(subject.Title);
        var folded = TurkishFold.Fold(baseTitle);
        var filler = language is not null && Fillers.TryGetValue(language, out var own) ? own : AnyFiller;
        return new DuplicateFeatures
        {
            Subject = subject,
            BaseTitle = folded,
            Words = Words(folded, filler),
            Trigrams = Trigrams(folded),
            SummaryWords = Words(TurkishFold.Fold(subject.Summary), filler),
            Part = part,
        };
    }

    /// <summary>Compares a new concept with one earlier concept.</summary>
    public DuplicateResult Compare(DuplicateFeatures candidate, DuplicateFeatures earlier)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(earlier);
        var title = TitleSimilarity(candidate, earlier);
        var summary = candidate.SummaryWords.Count >= 3 && earlier.SummaryWords.Count >= 3 ? Jaccard(candidate.SummaryWords, earlier.SummaryWords) : -1;
        var similarity = summary < 0 || candidate.BaseTitle == earlier.BaseTitle
            ? title
            : (title * (1 - SummaryWeight)) + (summary * SummaryWeight);
        var other = earlier.Subject;

        var sameSeries = candidate.BaseTitle.Length > 0 && (candidate.BaseTitle == earlier.BaseTitle
            || Dice(candidate.Trigrams, earlier.Trigrams) >= SameSeries);
        if (sameSeries && candidate.Part > 0 && earlier.Part > 0)
        {
            return candidate.Part == earlier.Part
                ? new DuplicateResult(DuplicateKind.Duplicate, Math.Max(similarity, 0.9), other.Id, other.Number, other.Title)
                : new DuplicateResult(DuplicateKind.Continuation, similarity, other.Id, other.Number, other.Title);
        }

        if (similarity >= Duplicate)
        {
            // A part number on one side only ("X" and "X — Part 2") is a continuation.
            return candidate.Part != earlier.Part && (candidate.Part > 1 || earlier.Part > 1)
                ? new DuplicateResult(DuplicateKind.Continuation, similarity, other.Id, other.Number, other.Title)
                : new DuplicateResult(DuplicateKind.Duplicate, similarity, other.Id, other.Number, other.Title);
        }

        return similarity >= Similar
            ? new DuplicateResult(DuplicateKind.Similar, similarity, other.Id, other.Number, other.Title)
            : DuplicateResult.None with { Similarity = similarity };
    }

    /// <summary>The heaviest result against a list (the most similar of the same weight).</summary>
    public DuplicateResult Check(DuplicateFeatures candidate, IEnumerable<DuplicateFeatures> earlier)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        var best = DuplicateResult.None;
        foreach (var e in earlier)
        {
            best = best.Heavier(Compare(candidate, e));

            if (best.Kind == DuplicateKind.Duplicate && best.Similarity >= 0.999)
            {
                break;
            }
        }

        return best;
    }

    /// <summary>
    /// The heaviest result against a list where a match with an earlier concept <paramref name="soft"/> names (its id) only counts as similar
    /// (<see cref="DuplicateResult.Softened"/>). The two groups are weighed apart, so a duplicate of a hard earlier concept (one whose video was
    /// made) is never hidden behind an equally close soft one (a retryable concept of the same title): the hard group's best result stays as it is,
    /// the soft group's best is softened, and the heavier of the two wins.
    /// </summary>
    public DuplicateResult Check(DuplicateFeatures candidate, IReadOnlyCollection<DuplicateFeatures> earlier, Func<Guid, bool> soft)
    {
        ArgumentNullException.ThrowIfNull(earlier);
        ArgumentNullException.ThrowIfNull(soft);
        var hard = Check(candidate, earlier.Where(e => !soft(e.Subject.Id)));
        return hard.Kind == DuplicateKind.Duplicate ? hard : hard.Heavier(Check(candidate, earlier.Where(e => soft(e.Subject.Id))).Softened());
    }

    /// <summary>
    /// Checks a batch in order; an accepted concept joins the history for the ones after it. <paramref name="language"/>: the profile's output
    /// language (its filler words are left out; null: those of every language). <paramref name="soft"/> (release 3): whether a duplicate of
    /// the candidate (first id) against the earlier one (second id) is only marked similar, never thrown away: a retryable concept (written,
    /// no video) or a sibling concept of the same topic; null = none.
    /// </summary>
    public IReadOnlyList<DuplicateVerdict> Sift(IEnumerable<DuplicateSubject> candidates, IEnumerable<DuplicateSubject> history, string? language = null,
        Func<Guid, Guid, bool>? soft = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(history);
        var pool = history.Select(h => Features(h, language)).ToList();
        var verdicts = new List<DuplicateVerdict>();
        foreach (var candidate in candidates)
        {
            var features = Features(candidate, language);
            var result = soft is null ? Check(features, pool) : Check(features, pool, other => soft(candidate.Id, other));

            verdicts.Add(new DuplicateVerdict(candidate, result));
            if (result.Accepted)
            {
                pool.Add(features);
            }
        }

        return verdicts;
    }

    /// <summary>
    /// Separates the part marker from a title: "Nika Riot — Part 2" → ("Nika Riot", 2); "Nika İsyanı 2. bölüm", "Bölüm 3", "Episode 4",
    /// "(5. kısım)", "#6". No marker → (title, 0).
    /// </summary>
    public (string BaseTitle, int Part) SplitPart(string? title)
    {
        var text = (title ?? string.Empty).Trim();
        foreach (var regex in new[] { PartAfter(), PartBefore() })
        {
            var match = regex.Match(text);
            if (!match.Success || !int.TryParse(match.Groups["no"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                || number is <= 0 or > 10_000)
            {
                continue;
            }

            var baseTitle = (text[..match.Index] + " " + text[(match.Index + match.Length)..]).Trim(' ', '-', '–', '—', ':', '|', ',', '(', ')');
            return (baseTitle.Length > 0 ? baseTitle : text, number);
        }

        return (text, 0);
    }

    private HashSet<string> Words(string folded, HashSet<string> filler) =>
        folded.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 2 && !filler.Contains(w))
            .Select(w => w.All(char.IsDigit) || w.Length <= 6 ? w : w[..6])
            .ToHashSet(StringComparer.Ordinal);

    private HashSet<string> Trigrams(string folded)
    {
        var padded = " " + folded.Replace(" ", "  ", StringComparison.Ordinal) + " ";
        var set = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i + 3 <= padded.Length; i++)
        {
            set.Add(padded.Substring(i, 3));
        }

        return set;
    }

    private double TitleSimilarity(DuplicateFeatures a, DuplicateFeatures b)
    {
        if (a.BaseTitle.Length == 0 || b.BaseTitle.Length == 0)
        {
            return 0;
        }

        return a.BaseTitle == b.BaseTitle ? 1 : (Jaccard(a.Words, b.Words) + Dice(a.Trigrams, b.Trigrams)) / 2;
    }

    private double Jaccard(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var common = a.Count(b.Contains);
        return (double)common / (a.Count + b.Count - common);
    }

    private double Dice(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var common = a.Count(b.Contains);
        return 2.0 * common / (a.Count + b.Count);
    }

    [GeneratedRegex(@"[\s\-–—:|,(]*(?<no>\d{1,5})\s*(?:\.|'?(?:st|nd|rd|th)|e|ème|ª|º)?\s*(?:bölüm|bolum|kısım|kisim|part|episode|teil|folge|parte|partie|épisode|episodio|episódio|capítulo|capitulo|puntata|deel|aflevering|część|czesc|odcinek|часть|серия|avsnitt|bagian)\b\)?", RegexOptions.IgnoreCase)]
    private static partial Regex PartAfter();

    [GeneratedRegex(@"[\s\-–—:|,(]*(?<![\p{L}\p{M}])(?:bölüm|bolum|kısım|kisim|part|episode|teil|folge|parte|partie|épisode|episodio|episódio|capítulo|capitulo|puntata|deel|aflevering|część|czesc|odcinek|часть|серия|avsnitt|bagian|ep\.?|#)\s*(?<no>\d{1,5})\b\)?", RegexOptions.IgnoreCase)]
    private static partial Regex PartBefore();
}
