using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Providers.Music;

/// <summary>
/// ElevenLabs Music (music 1; the "Compose music" API reference, read on 3 Dec 2026): a prompt (English gives the best result for styles, other
/// languages are taken), <c>music_length_ms</c> 3 000–600 000, <c>force_instrumental</c>; a negative style only in a composition plan, and a
/// seed cannot go with a prompt, so it declares no settings. Music 2 (Eleven Music's best practices, read on 3 Dec 2026): genre, mood,
/// instruments, "130 BPM", "in A minor", the voice and the structure in the prompt, exclusions said plainly ("no drums"), the user's own
/// words in the prompt (no tag syntax and no layout is documented for a prompt, so tags are sent as written and flagged, and the words are laid
/// out as Lyria's guide shows: <see cref="SongMusicPromptStyleBase"/>, our choice); without words it writes its own; "instrumental only" (and
/// <c>force_instrumental</c>) keeps it without words. Its length is the request's <c>music_length_ms</c>, never said in the prompt.
/// </summary>
public sealed class ElevenMusicModel(CatalogModel catalog) : MusicModelBase(catalog)
{
    private static readonly SongMusicPromptStyle Description = new();

    private readonly MusicAbilities _abilities = new(ElevenLabsMusicGenerator.MaxMs / 1000, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.AnyLanguage)
    {
        Lyrics = catalog.MusicLyrics,
        KeepsUnknownTags = true,
        WritesLyrics = true,
        Fields = MusicAbilities.Described | MusicPromptField.Exclusions | MusicPromptField.Tempo | MusicPromptField.Key | MusicPromptField.Vocal
            | MusicPromptField.Structure,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Description;

    /// <inheritdoc />
    protected override void Declare()
    {
        // No settings: with a prompt the API takes only the length and whether it is instrumental.
    }
}
