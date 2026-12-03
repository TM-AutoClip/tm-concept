using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// The SongGeneration models (music 1; SongGeneration's README at the pinned commit, read on 3 Dec 2026): the description is comma-separated
/// tags (gender, genre, emotion, instruments; the predefined English tags work best), the words in sections, instrumental ones without words
/// and sung ones with them, separated by ";"; up to 2:30 (base, base-new) or 4:30. The model chooses its length from the sections (no length
/// argument): a piece that comes back shorter than asked is measured and, the model being free, joined with another. Its command line has no
/// generation settings, so it declares none. Music 2: its description is tags (voice, genre, mood, instruments), its words take only the
/// README's section tags (another tag is left out, the words box flags it), and each model sings its README's languages (the model's data).
/// Review of music 2: the README's gender dimension is <c>female</c> / <c>male</c>, so its voices are those two words (the form's
/// "female vocal", duet and choir are not offered for it).
/// </summary>
public sealed class SongGenerationMusicModel(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    private static readonly TagListMusicPromptStyle Tags = new(", ", ".");

    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly)
    {
        Lyrics = catalog.MusicLyrics,
        LyricTags =
        [
            new MusicLyricTag("intro_short", "[intro-short]"), new MusicLyricTag("intro_medium", "[intro-medium]"), new MusicLyricTag("verse", "[verse]"),
            new MusicLyricTag("chorus", "[chorus]"), new MusicLyricTag("bridge", "[bridge]"), new MusicLyricTag("inst_short", "[inst-short]"),
            new MusicLyricTag("inst_medium", "[inst-medium]"), new MusicLyricTag("outro_short", "[outro-short]"), new MusicLyricTag("outro_medium", "[outro-medium]"),
        ],
        LyricLanguages = variant.Sings,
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
        // No settings: upstream's generation takes none from its command line.
    }
}
