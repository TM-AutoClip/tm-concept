using Shouldly;
using TMConcept.Core.Music;

namespace TMConcept.Tests.Core;

/// <summary>
/// Music 2 (3 Dec 2026, TODO "Müzik üretimi detaylı istem" (1): "yer tutucular bulunur, eklenebilir ve görünür"): the written words are read
/// for the chosen model: a tag by the model's own text or by its name on screen becomes the model's tag, a model that reads its tags as text
/// takes combined and numbered ones and keeps an unknown one as written, a model with a fixed list drops it, and what is sent loses the lines
/// a dropped tag left empty. Pure: no model runs.
/// </summary>
public sealed class MusicLyricsReaderTests
{
    private static readonly MusicTagNames Turkish = new(
    [
        new KeyValuePair<string, IReadOnlyList<string>>("chorus", ["koro", "nakarat"]),
        new KeyValuePair<string, IReadOnlyList<string>>("verse", ["kıta"]),
        new KeyValuePair<string, IReadOnlyList<string>>("whispered", ["fısıldayarak"]),
        new KeyValuePair<string, IReadOnlyList<string>>("rising", ["yükselerek"]),
    ]);

    /// <summary>A model that reads its tags as text (ACE-Step's shape).</summary>
    private static readonly MusicAbilities Free = new(600, 1, MusicLengthKind.Asked, MusicAbilities.EnglishOnly)
    {
        Lyrics = true,
        KeepsUnknownTags = true,
        LyricTags = [new MusicLyricTag("chorus", "[Chorus]"), new MusicLyricTag("verse", "[Verse]"), new MusicLyricTag("whispered", "[whispered]")],
    };

    /// <summary>A model with a fixed list (SongGeneration's shape).</summary>
    private static readonly MusicAbilities Strict = new(270, 1, MusicLengthKind.Own, MusicAbilities.EnglishOnly)
    {
        Lyrics = true,
        LyricTags = [new MusicLyricTag("chorus", "[chorus]"), new MusicLyricTag("verse", "[verse]")],
    };

    private readonly MusicLyricsReader _reader = new();

    [Fact]
    public void ATagByItsNameOnScreenOrByTheModelsTextBecomesTheModelsTag()
    {
        var tokens = _reader.Read("[KORO]\nla la\n[Verse]\nbir iki", Free, Turkish);

        tokens.Select(t => t.Kind).ShouldBe([MusicLyricTokenKind.Tag, MusicLyricTokenKind.Text, MusicLyricTokenKind.Tag, MusicLyricTokenKind.Text]);
        tokens[0].Written.ShouldBe("[Chorus]", "Turkish letters and case folded: [KORO] is the chorus");
        tokens[2].Written.ShouldBe("[Verse]");
        string.Concat(tokens.Select(t => t.Text)).ShouldBe("[KORO]\nla la\n[Verse]\nbir iki", "the pieces make up the words as written");
        _reader.Written(tokens).ShouldBe("[Chorus]\nla la\n[Verse]\nbir iki");
    }

    [Fact]
    public void AModelThatReadsTagsAsTextTakesThemCombinedAndNumberedAndKeepsAnUnknownOne()
    {
        var tokens = _reader.Read("[koro - fısıldayarak]\nla\n[kıta 2]\nlo\n[yükselerek]\nhey", Free, Turkish);

        tokens[0].Written.ShouldBe("[Chorus - whispered]");
        tokens[2].Written.ShouldBe("[Verse 2]", "a numbered section keeps its number");
        tokens[4].Kind.ShouldBe(MusicLyricTokenKind.Unknown, "this model declares no rising tag");
        tokens[4].Written.ShouldBe("[yükselerek]", "sent as written");
    }

    [Fact]
    public void AModelWithAFixedListDropsAnUnknownTagAndItsEmptyLine()
    {
        var tokens = _reader.Read("[koro]\nla\n\n[yükselerek]\n\n[kıta 2]\nlo\n[koro - fısıldayarak]", Strict, Turkish);

        tokens.Where(t => t.Kind == MusicLyricTokenKind.Unknown).Select(t => t.Text).ShouldBe(["[yükselerek]", "[kıta 2]", "[koro - fısıldayarak]"],
            "no numbers, no combinations, no tag outside its list");
        tokens.Where(t => t.Kind == MusicLyricTokenKind.Unknown).ShouldAllBe(t => t.Written.Length == 0);
        _reader.Written(tokens).ShouldBe("[chorus]\nla\n\nlo");
    }

    [Fact]
    public void BracketsAcrossLinesOrTooLongAreWordsNotTags()
    {
        var long60 = "[" + new string('a', 61) + "]";
        var tokens = _reader.Read("[open\nclose] " + long60, Free, MusicTagNames.None);

        tokens.ShouldAllBe(t => t.Kind == MusicLyricTokenKind.Text);
    }
}
