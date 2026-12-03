using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Providers.Music;

/// <summary>
/// Lyria 3.5 (music 1): a whole song of "a couple of minutes" (<see cref="MusicGenerationRules.SongSeconds"/>), its length only asked for in the
/// prompt, billed per song. A song is not joined to another: a longer video loops it.
/// </summary>
public sealed class LyriaSongMusicModel(CatalogModel catalog) : LyriaMusicModelBase(catalog)
{
    private readonly MusicAbilities _abilities = new(MusicGenerationRules.SongSeconds, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.AnyLanguage)
    {
        LyricTags = Tags,
        JoinsPieces = false,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;
}
