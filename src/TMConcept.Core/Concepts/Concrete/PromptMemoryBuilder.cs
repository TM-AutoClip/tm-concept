using System.Globalization;
using System.Text;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Profiles;
using TMConcept.Core.Text;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Concepts;

/// <summary>
/// Writes a profile's past for the prompts, locally (no model call; 10 Nov 2026, the developer: "with 1 000 videos, adding 1 000 lines is
/// silly"). 0.1.9 listed up to 1 500 titles one by one (about 25 000 tokens a call); now:
/// <list type="bullet">
/// <item>Covered (release 3: only what became a video, <see cref="TopicHistory.Produced"/>; until then every concept): the newest <see cref="PromptMemoryLimits.CoveredNewest"/>
/// titles one per line; the older ones condensed into at most <see cref="PromptMemoryLimits.CoveredThemeLines"/>
/// lines: a series as "Nika Riot — Part 1–4", then themes as "Vikings ×12: example; example" (the word most of the remaining titles share,
/// picked again and again, so "Hagia Sophia" is found wherever it stands in a title; a word of the channel content or one most titles share,
/// such as "Ottoman" on an Ottoman channel, names no theme), then single titles. The whole block is cut to
/// <see cref="PromptMemoryLimits.CoveredMaxCharacters"/>; the newest titles leave <see cref="PromptMemoryLimits.CoveredOlderReserve"/> of it
/// to the condensed lines, so long titles do not push the older history out.</item>
/// <item>Retryable (release 3, <see cref="TopicHistory.Retryable"/>): concepts that never became a video, the newest
/// <see cref="PromptMemoryLimits.RetryableSent"/> with their concept type ("[list]"): the topic may come again with another angle or type.
/// The telling dislikes are listed in their own block, not here again.</item>
/// <item>Topic dislikes (🗑 "I did not like the topic"): the newest <see cref="PromptMemoryLimits.DislikesEach"/> titles one per line, the
/// older ones condensed (as the covered block's older titles) into at most <see cref="PromptMemoryLimits.DislikedOlderLines"/> more lines of
/// the same block, so an old disliked topic still steers the model away from its rewordings (the hard block of its exact text is
/// <see cref="TopicHistory.Blocked"/>).</item>
/// <item>Telling dislikes (🗑 "I did not like the telling"): the newest titles with the opening sentence of their narration (the hook, which
/// shows the telling; the summary when there is no content). Their topic was done, so they are covered too.</item>
/// <item>Wishes: the kept AI-edit instructions, each on one line, cut to <see cref="PromptMemoryLimits.WishMax"/>.</item>
/// <item>Rated videos (👍 / 👎 on a made video, 17 Nov 2026): the newest <see cref="PromptMemoryLimits.RatingsEach"/> of each kind with their
/// title and summary copies (so they outlive the concept). A disliked video's concept leaves the covered block (it is listed as the strongest
/// "stay away"); a liked one stays covered too (its topic is done; only its spirit is the example). How much a made or liked video steers
/// the next topics is the weighted interest (<see cref="Interest.IInterestReader"/>, release 3), not this block.</item>
/// </list>
/// The local duplicate check stays the hard guard against repeats; this only steers the model.
/// </summary>
public sealed class PromptMemoryBuilder(Duplicates.IDuplicateCheck duplicateCheck) : IPromptMemoryBuilder
{
    /// <summary>
    /// Builds the memory of <paramref name="concepts"/> (any order; the content is needed only for the telling dislikes) and
    /// <paramref name="wishes"/> (newest first) and <paramref name="ratings"/> (any order); the words of <paramref name="channelContent"/> name no
    /// theme. <paramref name="history"/>: the concepts sorted by <see cref="ITopicHistorySource"/> (the one place that decides which topic
    /// is done; nothing is sorted here).
    /// </summary>
    public PromptMemory Build(IReadOnlyList<Concept> concepts, IReadOnlyList<string> wishes, string contentLanguage, TopicHistory history,
        string? channelContent = null, IReadOnlyList<VideoRating>? ratings = null)
    {
        ArgumentNullException.ThrowIfNull(concepts);
        ArgumentNullException.ThrowIfNull(wishes);
        ArgumentNullException.ThrowIfNull(history);
        var rated = (ratings ?? []).OrderByDescending(r => r.RatedAtUtc).ToList();
        var disliked = rated.Where(r => r.Vote == VideoVote.Dislike).Take(PromptMemoryLimits.RatingsEach).ToList();
        var liked = rated.Where(r => r.Vote == VideoVote.Like).Take(PromptMemoryLimits.RatingsEach).ToList();
        var language = OutputLanguages.Of(contentLanguage);
        var newestFirst = concepts.OrderByDescending(c => c.Number).ToList();
        var trashed = newestFirst.Where(c => c.Status == ConceptStatus.Trashed)
            .OrderByDescending(c => c.DecidedAtUtc ?? c.CreatedAtUtc).ThenByDescending(c => c.Number).ToList();
        var allTopicDislikes = trashed.Where(c => c.TrashReason == TrashReason.Topic).ToList();
        var topicDislikes = allTopicDislikes.Take(PromptMemoryLimits.DislikesEach).ToList();
        var olderTopicDislikes = Condense([.. allTopicDislikes.Skip(PromptMemoryLimits.DislikesEach).Select(c => PromptText.Line(c.Title, ConceptLimits.TitleMax))],
            language, channelContent, PromptMemoryLimits.DislikedOlderLines);
        var tellingDislikes = trashed.Where(c => c.TrashReason == TrashReason.Telling).Take(PromptMemoryLimits.DislikesEach).ToList();
        var listed = topicDislikes.Select(c => c.Id).Concat(disliked.Where(r => r.ConceptId is not null).Select(r => r.ConceptId!.Value)).ToHashSet();

        // Release 3: only what became a video is covered ("never again"); a concept without a video is retryable and goes to its own block.
        var covered = history.Produced.Where(c => !listed.Contains(c.Id)).ToList();
        var telling = tellingDislikes.Select(c => c.Id).ToHashSet();
        var retryable = history.Retryable.Where(c => !telling.Contains(c.Id)).ToList();

        return new PromptMemory(
            covered.Count == 0 ? null : Covered(covered, language, channelContent),
            covered.Count,
            List(topicDislikes.Select(c => PromptText.Line(c.Title, ConceptLimits.TitleMax)).Concat(olderTopicDislikes)),
            List(tellingDislikes.Select(c => PromptText.Line(c.Title, ConceptLimits.TitleMax) + ": " + PromptText.Line(Opening(c), PromptMemoryLimits.DislikeSummaryMax))),
            List(wishes.Select(w => "«" + PromptText.Line(w, PromptMemoryLimits.WishMax) + "»").Where(w => w.Length > 2)),
            List(disliked.Select(Rated)),
            List(liked.Select(Rated)),
            List(retryable.Take(PromptMemoryLimits.RetryableSent).Select(Retry)));
    }

    /// <summary>A retryable concept's line: its title and, when known, the type it was written as ("Greek fire [list]").</summary>
    private static string Retry(Concept concept)
    {
        var title = PromptText.Line(concept.Title, ConceptLimits.TitleMax);
        return concept.ConceptType.Length > 0 ? title + " [" + concept.ConceptType + "]" : title;
    }

    /// <summary>"Title: summary" of a rated video (the title alone when there is no summary).</summary>
    private static string Rated(VideoRating rating)
    {
        var title = PromptText.Line(rating.Title, ConceptLimits.TitleMax);
        var summary = PromptText.Line(rating.Summary, PromptMemoryLimits.RatingSummaryMax);
        return summary.Length > 0 ? title + ": " + summary : title;
    }

    /// <summary>The covered block of <paramref name="newestFirst"/>: newest titles, then the condensed older ones, cut to the cap.</summary>
    private string Covered(List<Concept> newestFirst, OutputLanguage language, string? channelContent)
    {
        var newest = newestFirst.Take(PromptMemoryLimits.CoveredNewest)
            .Select(c => PromptText.Line(c.Title, ConceptLimits.TitleMax)).ToList();
        var older = Condense(newestFirst.Skip(PromptMemoryLimits.CoveredNewest).Select(c => PromptText.Line(c.Title, ConceptLimits.TitleMax)).ToList(), language,
            channelContent);

        // The newest titles leave room for the condensed older lines (with 80-character titles the 40 newest alone would fill the cap), then
        // the older lines are cut from their end until the whole block fits.
        var newestBudget = PromptMemoryLimits.CoveredMaxCharacters - Math.Min(Length(older), PromptMemoryLimits.CoveredOlderReserve);
        while (newest.Count > 0 && Length(newest) > newestBudget)
        {
            newest.RemoveAt(newest.Count - 1);
        }

        while (older.Count > 0 && Length(newest) + Length(older) > PromptMemoryLimits.CoveredMaxCharacters)
        {
            older.RemoveAt(older.Count - 1);
        }

        return List(newest.Concat(older)) ?? string.Empty;
    }

    private static int Length(List<string> lines) => lines.Sum(l => l.Length + 3);

    /// <summary>The first sentence the narration says (the [on screen: …] lines and marks left out); the summary when there is none.</summary>
    private static string Opening(Concept concept)
    {
        var spoken = new StringBuilder();
        var depth = 0;
        foreach (var ch in concept.Content ?? string.Empty)
        {
            if (ch == '[')
            {
                depth++;
            }
            else if (ch == ']' && depth > 0)
            {
                depth--;
            }
            else if (depth == 0)
            {
                spoken.Append(char.IsWhiteSpace(ch) ? ' ' : ch);
                if ((ch is '.' or '!' or '?' or '…') && spoken.ToString().Trim().Length > 1)
                {
                    break;
                }
            }
        }

        var opening = string.Join(' ', spoken.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return opening.Length > 0 ? opening : concept.Summary;
    }

    /// <summary>
    /// The older titles (newest first) in at most <paramref name="maxLines"/> lines (default <see cref="PromptMemoryLimits.CoveredThemeLines"/>): series, themes with counts,
    /// then single titles. A word of <paramref name="channelContent"/> or one shared by more than
    /// <see cref="PromptMemoryLimits.ThemeShareMax"/> percent of the titles names no theme: on a single-subject channel it would take in
    /// nearly every title and tell the model nothing.
    /// </summary>
    public List<string> Condense(IReadOnlyList<string> olderNewestFirst, OutputLanguage language, string? channelContent = null,
        int maxLines = PromptMemoryLimits.CoveredThemeLines)
    {
        ArgumentNullException.ThrowIfNull(olderNewestFirst);
        ArgumentNullException.ThrowIfNull(language);
        var lines = new List<string>();
        var split = olderNewestFirst.Where(t => t.Length > 0).Select(t => (Title: t, Split: duplicateCheck.SplitPart(t))).ToList();
        foreach (var series in split.Where(s => s.Split.Part > 0).GroupBy(s => TurkishFold.Fold(s.Split.BaseTitle)).OrderByDescending(g => g.Count()))
        {
            var parts = series.Select(s => s.Split.Part).Distinct().Order().ToList();
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{series.First().Split.BaseTitle} — {language.PartWord} {Ranges(parts)}"));
        }

        // The filler words of the language and the English ones (as the word duplicate check uses them; titles often mix both).
        var stop = TitleStems.StopWords(language);
        var rest = split.Where(s => s.Split.Part == 0).Select(s => (s.Title, Stems: TitleStems.Of(s.Title, stop))).ToList();
        var skip = TitleStems.Of(channelContent ?? string.Empty, stop).Keys.ToHashSet(StringComparer.Ordinal);
        if (rest.Count >= PromptMemoryLimits.ThemeShareMinTitles)
        {
            skip.UnionWith(rest.SelectMany(r => r.Stems.Keys).GroupBy(k => k, StringComparer.Ordinal)
                .Where(g => g.Count() * 100 > rest.Count * PromptMemoryLimits.ThemeShareMax).Select(g => g.Key));
        }

        while (lines.Count < maxLines && rest.Count > 1)
        {
            var best = rest.SelectMany(r => r.Stems.Keys).Where(k => !skip.Contains(k)).GroupBy(s => s, StringComparer.Ordinal)
                .Select(g => (Stem: g.Key, Count: g.Count()))
                // Ties: the longer stem (more specific: "sophia" before "year"), then the alphabet (the same lines every time).
                .OrderByDescending(g => g.Count).ThenByDescending(g => g.Stem.Length).ThenBy(g => g.Stem, StringComparer.Ordinal).FirstOrDefault();
            if (best.Count < 2)
            {
                break;
            }

            var group = rest.Where(r => r.Stems.ContainsKey(best.Stem)).ToList();
            var word = group.Select(r => r.Stems[best.Stem]).GroupBy(w => w, StringComparer.Ordinal)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Length).First().Key;
            var examples = string.Join("; ", group.Take(2).Select(r => Short(r.Title)));
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{word} ×{group.Count}: {examples}"));
            rest.RemoveAll(r => r.Stems.ContainsKey(best.Stem));
        }

        lines.AddRange(rest.Take(Math.Max(0, maxLines - lines.Count)).Select(r => r.Title));
        return lines.Take(maxLines).ToList();
    }

    private static string Short(string title) =>
        title.Length > PromptMemoryLimits.ThemeExampleMax ? title[..PromptMemoryLimits.ThemeExampleMax].TrimEnd() + "…" : title;

    /// <summary>Lines as one value: each on its own line after "- ", starting with a line break (so it follows its heading); <c>null</c> when none.</summary>
    private static string? List(IEnumerable<string> lines)
    {
        var text = new StringBuilder();
        foreach (var line in lines.Where(l => l.Length > 0))
        {
            text.Append("\n- ").Append(line);
        }

        return text.Length == 0 ? null : text.ToString();
    }

    private static string Ranges(List<int> parts)
    {
        var ranges = new List<string>();
        for (var i = 0; i < parts.Count; i++)
        {
            var start = parts[i];
            while (i + 1 < parts.Count && parts[i + 1] == parts[i] + 1)
            {
                i++;
            }

            ranges.Add(start == parts[i] ? start.ToString(CultureInfo.InvariantCulture) : string.Create(CultureInfo.InvariantCulture, $"{start}–{parts[i]}"));
        }

        return string.Join(", ", ranges);
    }
}
