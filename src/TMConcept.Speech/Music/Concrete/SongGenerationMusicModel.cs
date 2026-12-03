using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// The SongGeneration models (music 1; SongGeneration's README at the pinned commit, read on 3 Dec 2026): the description is comma-separated
/// tags (gender, genre, emotion, instruments; the predefined English tags work best), the words in sections, instrumental ones without words
/// and sung ones with them, separated by ";"; up to 2:30 (base, base-new) or 4:30. The model chooses its length from the sections (no length
/// argument): a piece that comes back shorter than asked is measured and, the model being free, joined with another. Its command line has no
/// generation settings, so it declares none.
/// </summary>
public sealed class SongGenerationMusicModel(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly)
    {
        Lyrics = catalog.MusicLyrics,
        LyricTags = ["[intro-short]", "[intro-medium]", "[verse]", "[chorus]", "[bridge]", "[inst-short]", "[inst-medium]", "[outro-short]", "[outro-medium]"],
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override void Declare()
    {
        // No settings: upstream's generation takes none from its command line.
    }
}
