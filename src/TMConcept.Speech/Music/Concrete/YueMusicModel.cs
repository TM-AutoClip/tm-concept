using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// The YuE 1 models (music 1; YuE-exllamav2's README, read on 3 Dec 2026): English genre tags (genre, instrument, mood, gender, timbre; its
/// top 200 tags work best), English words (the en-cot checkpoints) in sections labelled <c>[verse]</c>, <c>[chorus]</c>, <c>[bridge]</c>,
/// <c>[outro]</c> and separated by an empty line (<c>[intro]</c> is less stable), about 30 s a section and two sections below a 24 GB card.
/// The model chooses its length; it declares no settings yet (the section count is bound to the card's memory). Music 2: its genre prompt
/// is tags separated by spaces (voice, genre, mood, instruments); its words take only the four section tags (another one is left out and
/// flagged). Review of music 2: gender is one of the five dimensions of its tagging guide and the README's example says it with one word
/// ("inspiring female uplifting pop airy vocal electronic bright vocal vocal"), so its voices are <c>female</c> / <c>male</c>, not "female vocal".
/// </summary>
public sealed class YueMusicModel(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    private static readonly TagListMusicPromptStyle Tags = new(" ");

    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly)
    {
        Lyrics = catalog.MusicLyrics,
        LyricTags =
        [
            new MusicLyricTag("verse", "[verse]"), new MusicLyricTag("chorus", "[chorus]"), new MusicLyricTag("bridge", "[bridge]"),
            new MusicLyricTag("outro", "[outro]"),
        ],
        LyricLanguages = MusicAbilities.EnglishOnly,
        Vocals = [new MusicWord("female", "music.vocal.female"), new MusicWord("male", "music.vocal.male")],
        Fields = MusicAbilities.Tagged,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Tags;

    /// <inheritdoc />
    protected override void Declare()
    {
        // No settings yet: YuE-exllamav2's section count is bound to the card's memory (two below 24 GB).
    }
}
