using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Providers.Music;

/// <summary>
/// Lyria 3.5 (music 1): a whole song of "a couple of minutes" (<see cref="MusicGenerationRules.SongSeconds"/>), its length only asked for in the
/// prompt, billed per song. A song is not joined to another: a longer video loops it. Review of music 2: the prompt says the planned length
/// ("a 120-second song"; the page: "You can influence the duration by specifying it in your prompt"), <see cref="SongLengthMusicPromptStyle"/>.
/// </summary>
public sealed class LyriaSongMusicModel(CatalogModel catalog) : LyriaMusicModelBase(catalog)
{
    private static readonly SongLengthMusicPromptStyle Song = new();

    private readonly MusicAbilities _abilities = new(MusicGenerationRules.SongSeconds, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.AnyLanguage)
    {
        Lyrics = catalog.MusicLyrics,
        LyricTags = Tags,
        KeepsUnknownTags = true,
        WritesLyrics = true,
        Fields = PromptFields,
        JoinsPieces = false,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Song;
}
