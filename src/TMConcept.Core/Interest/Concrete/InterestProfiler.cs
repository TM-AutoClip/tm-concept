using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Core.Text;

namespace TMConcept.Core.Interest;

/// <summary>
/// <see cref="IInterestProfiler"/> (release 3). Every signal's weight halves every <see cref="InterestSettings.HalfLifeDays"/> days and the
/// signals of one item add up (a liked video: 1 + 3 + 6). Topic themes: the items with a positive score are grouped by their title and topic
/// words (<see cref="TitleStems"/>, as the covered block groups titles): again and again the word with the highest summed score takes its
/// items, so "Siege" wins over a word only one written concept has; a theme of a single item is named by its title. A word of the channel
/// content, or one most titles share, names no theme. Shares are of the listed themes; a theme under
/// <see cref="InterestSettings.MinThemePercent"/> is left out, and nothing is listed before <see cref="InterestSettings.MinItems"/> items
/// scored above zero. Low themes: the same over the items below zero. Styles: the style scores summed per concept type. Before the signals
/// read the items, each gets its <see cref="InterestItem.WrittenShare"/> (<see cref="Shared"/>).
/// </summary>
public sealed class InterestProfiler(IEnumerable<IInterestSignal> signals, IInterestSettingsProvider settings, TimeProvider clock) : IInterestProfiler
{
    /// <summary>Longest title shown as a theme's label or example.</summary>
    private const int TitleMax = 60;

    private readonly IReadOnlyList<IInterestSignal> _signals = [.. signals];

    /// <inheritdoc />
    public ChannelInterest Build(IReadOnlyList<InterestItem> items, OutputLanguage contentLanguage, string? channelContent)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(contentLanguage);
        var current = settings.Current;
        var now = clock.GetUtcNow();
        var evidence = Shared(items, current).SelectMany(i => _signals.SelectMany(s => s.Read(i, current))).ToList();
        double Aged(InterestEvidence e) => e.Weight * Math.Pow(0.5, Math.Max(0, (now - e.At).TotalDays) / Math.Max(1, current.HalfLifeDays));

        var topic = evidence.Where(e => e.Axis == InterestAxis.Topic).GroupBy(e => e.Item, ReferenceEqualityComparer.Instance)
            .Select(g => (Item: (InterestItem)g.Key!, Score: g.Sum(Aged))).ToList();
        var stop = TitleStems.StopWords(contentLanguage);
        var scored = topic.Select(t => (t.Item, t.Score, Stems: Stems(t.Item, stop))).ToList();
        var skip = TitleStems.Of(channelContent ?? string.Empty, stop).Keys.ToHashSet(StringComparer.Ordinal);
        if (scored.Count >= current.ThemeShareMinItems)
        {
            skip.UnionWith(scored.SelectMany(s => s.Stems.Keys).GroupBy(k => k, StringComparer.Ordinal)
                .Where(g => g.Count() * 100 > scored.Count * current.ThemeShareMax).Select(g => g.Key));
        }

        var liked = scored.Where(s => s.Score > 0).ToList();
        var themes = liked.Count < current.MinItems ? [] : Themes(liked, skip, current.MaxThemes);
        var total = themes.Sum(t => t.Score);
        var listed = themes.Select(t => t.Theme with { Percent = (int)Math.Round(t.Score * 100 / total, MidpointRounding.AwayFromZero) })
            .Where(t => t.Percent >= current.MinThemePercent).ToList();
        var low = Themes([.. scored.Where(s => s.Score < 0).Select(s => (s.Item, -s.Score, s.Stems))], skip, current.MaxLowThemes).Select(t => t.Theme).ToList();

        var styles = evidence.Where(e => e.Axis == InterestAxis.Style).GroupBy(e => e.Item.ConceptType, StringComparer.Ordinal)
            .Select(g => (Type: g.Key, Score: g.Sum(Aged))).ToList();
        var positive = styles.Where(s => s.Score > 0).OrderByDescending(s => s.Score).ThenBy(s => s.Type, StringComparer.Ordinal).ToList();
        var positiveTotal = positive.Sum(s => s.Score);
        return new ChannelInterest(listed, low,
            [.. positive.Select(s => new StyleShare(s.Type, (int)Math.Round(s.Score * 100 / positiveTotal, MidpointRounding.AwayFromZero)))],
            [.. styles.Where(s => s.Score < 0).OrderBy(s => s.Score).ThenBy(s => s.Type, StringComparer.Ordinal).Select(s => s.Type)],
            Math.Clamp(current.ExplorePercent, 0, 100));
    }

    /// <summary>
    /// The items with their <see cref="InterestItem.WrittenShare"/>: the concepts of one topic (folded) share one written point; the topicless
    /// concepts of one run share at most <see cref="InterestSettings.RunWrittenMax"/>; any other item (hand-written, or a rated video whose
    /// concept is gone) counts a whole one.
    /// </summary>
    private static List<InterestItem> Shared(IReadOnlyList<InterestItem> items, InterestSettings settings)
    {
        var perTopic = items.Where(i => i.Topic.Length > 0).GroupBy(i => TurkishFold.Fold(i.Topic), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        var perRun = items.Where(i => i.Topic.Length == 0 && i.RunId is not null).GroupBy(i => i.RunId!.Value).ToDictionary(g => g.Key, g => g.Count());
        double Share(InterestItem item) =>
            item.Topic.Length > 0 ? 1.0 / perTopic[TurkishFold.Fold(item.Topic)]
            : item.RunId is { } run ? Math.Min(1, Math.Max(0, settings.RunWrittenMax) / perRun[run])
            : 1;
        return [.. items.Select(i => i with { WrittenShare = Share(i) })];
    }

    /// <summary>
    /// At most <paramref name="max"/> themes of <paramref name="items"/> (all with a positive score): the word whose items sum the highest
    /// score takes them, then the next; ties go to more items, then the longer word, then the alphabet (the same lines every time).
    /// </summary>
    private static List<(InterestTheme Theme, double Score)> Themes(List<(InterestItem Item, double Score, Dictionary<string, string> Stems)> items, HashSet<string> skip, int max)
    {
        var found = new List<(InterestTheme, double)>();
        var rest = items.ToList();
        while (found.Count < max && rest.Count > 0)
        {
            var best = rest.SelectMany(r => r.Stems.Keys.Where(k => !skip.Contains(k)).Select(k => (Stem: k, r.Score)))
                .GroupBy(x => x.Stem, StringComparer.Ordinal)
                .Select(g => (Stem: g.Key, Score: g.Sum(x => x.Score), Count: g.Count()))
                .OrderByDescending(g => g.Score).ThenByDescending(g => g.Count).ThenByDescending(g => g.Stem.Length).ThenBy(g => g.Stem, StringComparer.Ordinal)
                .FirstOrDefault();
            if (best.Stem is null)
            {
                break;
            }

            var group = rest.Where(r => r.Stems.ContainsKey(best.Stem)).OrderByDescending(r => r.Score).ToList();
            var top = Short(group[0].Item.Title);
            var theme = group.Count == 1
                ? new InterestTheme(top, 0, string.Empty)
                : new InterestTheme(group.Select(r => r.Stems[best.Stem]).GroupBy(w => w, StringComparer.Ordinal)
                    .OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Length).ThenBy(g => g.Key, StringComparer.Ordinal).First().Key, 0, top);
            found.Add((theme, best.Score));
            rest.RemoveAll(group.Contains);
        }

        return found;
    }

    /// <summary>The stems of an item's title and topic together.</summary>
    private static Dictionary<string, string> Stems(InterestItem item, HashSet<string> stop)
    {
        var stems = TitleStems.Of(item.Title, stop);
        foreach (var (stem, word) in TitleStems.Of(item.Topic, stop))
        {
            stems.TryAdd(stem, word);
        }

        return stems;
    }

    private static string Short(string title) => title.Length > TitleMax ? title[..TitleMax].TrimEnd() + "…" : title;
}
