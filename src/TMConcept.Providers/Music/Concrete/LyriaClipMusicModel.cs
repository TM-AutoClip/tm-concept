using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Providers.Music;

/// <summary>
/// Lyria 3 Clip (music 1): always makes its own length (the catalog's <c>musicSeconds</c>, 30 s; also its shortest), billed per clip, so a
/// longer length is joined from clips (60 s = three clips with two cross-fades).
/// </summary>
public sealed class LyriaClipMusicModel(CatalogModel catalog) : LyriaMusicModelBase(catalog)
{
    // Its length is always its own: the prompt never says one.
    private static readonly SongMusicPromptStyle Song = new();

    private readonly MusicAbilities _abilities = new(catalog.MusicSeconds, catalog.MusicSeconds, MusicLengthKind.Fixed, MusicAbilities.AnyLanguage)
    {
        Lyrics = catalog.MusicLyrics,
        LyricTags = Tags,
        KeepsUnknownTags = true,
        WritesLyrics = true,
        Fields = PromptFields,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Song;
}
