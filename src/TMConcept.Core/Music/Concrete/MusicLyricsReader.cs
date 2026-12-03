using System.Text;
using System.Text.RegularExpressions;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicLyricsReader" />
public sealed partial class MusicLyricsReader : IMusicLyricsReader
{
    /// <summary>What joins tags into one (ACE-Step's tutorial: <c>[Bridge - whispered]</c>).</summary>
    public const string Combiner = " - ";

    /// <inheritdoc />
    public IReadOnlyList<IMusicLyricToken> Read(string lyrics, IMusicAbilities abilities, IMusicTagNames names)
    {
        ArgumentNullException.ThrowIfNull(lyrics);
        ArgumentNullException.ThrowIfNull(abilities);
        ArgumentNullException.ThrowIfNull(names);
        var tokens = new List<IMusicLyricToken>();
        var at = 0;
        foreach (Match match in Bracket().Matches(lyrics))
        {
            if (match.Index > at)
            {
                var words = lyrics[at..match.Index];
                tokens.Add(new MusicLyricToken(MusicLyricTokenKind.Text, words, words));
            }

            tokens.Add(Tag(match.Value, match.Groups[1].Value, abilities, names));
            at = match.Index + match.Length;
        }

        if (at < lyrics.Length)
        {
            var rest = lyrics[at..];
            tokens.Add(new MusicLyricToken(MusicLyricTokenKind.Text, rest, rest));
        }

        return tokens;
    }

    /// <inheritdoc />
    public string Written(IReadOnlyList<IMusicLyricToken> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var text = string.Concat(tokens.Select(t => t.Written));

        // A dropped tag on a line of its own leaves the line empty: lines keep their own ends, at most one empty line between blocks.
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Select(l => l.TrimEnd()).ToList();
        var kept = new StringBuilder();
        var empty = 0;
        foreach (var line in lines)
        {
            empty = line.Length == 0 ? empty + 1 : 0;
            if (empty <= 1)
            {
                kept.Append(line).Append('\n');
            }
        }

        return kept.ToString().Trim();
    }

    private static MusicLyricToken Tag(string text, string inner, IMusicAbilities abilities, IMusicTagNames names)
    {
        // A model that reads its tags as text takes them combined ("[Chorus - whispered]"); one with a fixed list only takes its own tags.
        var parts = abilities.KeepsUnknownTags ? inner.Split(Combiner, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : [inner.Trim()];
        var found = parts.Select(p => Inner(p, abilities, names)).ToList();
        if (found.Count > 0 && found.All(t => t is not null))
        {
            return new MusicLyricToken(MusicLyricTokenKind.Tag, text, "[" + string.Join(Combiner, found) + "]");
        }

        return new MusicLyricToken(MusicLyricTokenKind.Unknown, text, abilities.KeepsUnknownTags ? text : string.Empty);
    }

    /// <summary>
    /// The model's own text of the tag named <paramref name="name"/> (without brackets); null when it has none. A model that reads its tags as
    /// text also takes a numbered section ("[Verse 2]", "[kıta 2]" = <c>Verse 2</c>; Lyria's and ACE-Step's examples number their verses).
    /// </summary>
    private static string? Inner(string name, IMusicAbilities abilities, IMusicTagNames names)
    {
        if (Find(name, abilities.LyricTags, names) is { } tag)
        {
            return tag.Inner;
        }

        var numbered = Numbered().Match(name);
        return abilities.KeepsUnknownTags && numbered.Success && Find(numbered.Groups[1].Value, abilities.LyricTags, names) is { } section
            ? section.Inner + " " + numbered.Groups[2].Value
            : null;
    }

    private static IMusicLyricTag? Find(string name, IReadOnlyList<IMusicLyricTag> tags, IMusicTagNames names)
    {
        var folded = MusicTagNames.Fold(name);
        var key = names.KeyOf(name);
        return tags.FirstOrDefault(t => MusicTagNames.Fold(t.Inner) == folded) ?? tags.FirstOrDefault(t => t.Key == key);
    }

    // A section name with a number after it ("Verse 2").
    [GeneratedRegex(@"^(.*\S)\s+(\d{1,2})$")]
    private static partial Regex Numbered();

    // A tag: text in square brackets on one line (no nested brackets), at most 60 characters.
    [GeneratedRegex(@"\[([^\[\]\r\n]{1,60})\]")]
    private static partial Regex Bracket();
}
