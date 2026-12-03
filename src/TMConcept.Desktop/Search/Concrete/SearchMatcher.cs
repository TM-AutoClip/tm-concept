using TMConcept.Core.Text;

namespace TMConcept.Desktop.Search;

/// <inheritdoc cref="ISearchMatcher" />
/// <remarks>Folded with the app's one rule for comparing words (<see cref="TurkishFold"/>): punctuation is a space, so "Bizans'ın" is "bizans in".</remarks>
public sealed class SearchMatcher : ISearchMatcher
{
    /// <inheritdoc />
    public bool Matches(string query, IReadOnlyList<string> texts)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(texts);
        var words = TurkishFold.Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return true;
        }

        var text = TurkishFold.Fold(string.Join(' ', texts));
        return words.All(w => text.Contains(w, StringComparison.Ordinal));
    }
}
