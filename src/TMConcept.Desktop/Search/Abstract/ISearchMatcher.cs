namespace TMConcept.Desktop.Search;

/// <summary>
/// Whether what the user typed finds an entry of a searchable list (music 3, 3 Dec 2026: the video page's "Müziklerim" list, 100 pieces and
/// more): every word typed is in one of the entry's texts, without case and with Turkish letters folded (<c>"bizans"</c> finds
/// <c>"Bizans'ın Surları"</c>, <c>"ISTANBUL"</c> finds <c>"İstanbul"</c>), in any order. An empty search finds everything.
/// </summary>
public interface ISearchMatcher
{
    /// <summary>Whether <paramref name="query"/> finds the entry of <paramref name="texts"/>.</summary>
    bool Matches(string query, IReadOnlyList<string> texts);
}
