using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// YuE2 3B (music 1; its model card, read on 3 Dec 2026): a comma-separated English style ("English, jazz-funk, warm lead vocal, Rhodes, bass
/// and drums"), English and Chinese words in sections; the card names no section tags. It chooses its length from the words (the family
/// model's longest is the app's limit) and declares no settings yet (its pipeline's sampling options are not documented on the card). Music 2:
/// its style leads with the words' language as on the card, then voice, genre, mood and instruments; the card names no tags, so any tag
/// is sent as written (and flagged).
/// </summary>
public sealed class Yue2MusicModel(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    private static readonly LanguageTagListMusicPromptStyle Style = new(", ");

    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly)
    {
        Lyrics = catalog.MusicLyrics,
        KeepsUnknownTags = true,
        LyricLanguages = ["en", "zh"],
        Fields = MusicAbilities.Tagged,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Style;

    /// <inheritdoc />
    protected override void Declare()
    {
        // No settings yet: the card documents none for the style and words path the app runs.
    }
}
