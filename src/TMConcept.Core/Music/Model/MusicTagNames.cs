using TMConcept.Core.Text;

namespace TMConcept.Core.Music;

/// <summary>The names of the lyric tags (music 2): each folded name with its tag key (<see cref="IMusicTagNames"/>).</summary>
public sealed record MusicTagNames : IMusicTagNames
{
    private readonly Dictionary<string, string> _keys;

    /// <summary>Over <paramref name="names"/>: every tag key with its names (the key itself always names it).</summary>
    public MusicTagNames(IEnumerable<KeyValuePair<string, IReadOnlyList<string>>> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        _keys = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, list) in names)
        {
            foreach (var name in list.Prepend(key))
            {
                // The first tag that has a name keeps it (two tags never share a shown name in the language files).
                _keys.TryAdd(Fold(name), key);
            }
        }
    }

    /// <summary>No names besides the tags' own keys.</summary>
    public static MusicTagNames None { get; } = new([]);

    /// <inheritdoc />
    public string? KeyOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _keys.TryGetValue(Fold(name), out var key) ? key : null;
    }

    /// <summary>
    /// A name as it is compared (<see cref="TurkishFold"/>): lower case, Turkish letters folded, every other sign a single space
    /// (<c>"Grup  Halinde"</c> = <c>"grup halinde"</c>, <c>"Pre-Chorus"</c> = <c>"pre chorus"</c>).
    /// </summary>
    public static string Fold(string name) => TurkishFold.Fold(name);
}
