using System.Globalization;
using System.Text.RegularExpressions;
using TMConcept.Core.Profiles;
using TMConcept.Core.Text;

namespace TMConcept.Core.Duplicates;

/// <summary>The contract of <see cref="DuplicateCheck"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IDuplicateCheck
{
    /// <summary>Features of a concept written in <paramref name="language"/> (null: any output language).</summary>
    DuplicateFeatures Features(DuplicateSubject subject, string? language = null);

    /// <summary>Compares a new concept with one earlier concept.</summary>
    DuplicateResult Compare(DuplicateFeatures candidate, DuplicateFeatures earlier);

    /// <summary>The heaviest result against a list (the most similar of the same weight).</summary>
    DuplicateResult Check(DuplicateFeatures candidate, IEnumerable<DuplicateFeatures> earlier);

    /// <summary>
    /// The heaviest result against a list where a match with an earlier concept <paramref name="soft"/> names (its id) only counts as similar
    /// (<see cref="DuplicateResult.Softened"/>). The two groups are weighed apart, so a duplicate of a hard earlier concept (one whose video was
    /// made) is never hidden behind an equally close soft one (a retryable concept of the same title): the hard group's best result stays as it is,
    /// the soft group's best is softened, and the heavier of the two wins.
    /// </summary>
    DuplicateResult Check(DuplicateFeatures candidate, IReadOnlyCollection<DuplicateFeatures> earlier, Func<Guid, bool> soft);

    /// <summary>
    /// Checks a batch in order; an accepted concept joins the history for the ones after it. <paramref name="language"/>: the profile's output
    /// language (its filler words are left out; null: those of every language). <paramref name="soft"/> (release 3): whether a duplicate of
    /// the candidate (first id) against the earlier one (second id) is only marked similar, never thrown away: a retryable concept (written,
    /// no video) or a sibling concept of the same topic; null = none.
    /// </summary>
    IReadOnlyList<DuplicateVerdict> Sift(IEnumerable<DuplicateSubject> candidates, IEnumerable<DuplicateSubject> history, string? language = null,
    Func<Guid, Guid, bool>? soft = null);

    /// <summary>
    /// Separates the part marker from a title: "Nika Riot — Part 2" → ("Nika Riot", 2); "Nika İsyanı 2. bölüm", "Bölüm 3", "Episode 4",
    /// "(5. kısım)", "#6". No marker → (title, 0).
    /// </summary>
    (string BaseTitle, int Part) SplitPart(string? title);
}
