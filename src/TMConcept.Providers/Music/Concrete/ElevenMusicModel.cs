using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Providers.Music;

/// <summary>
/// ElevenLabs Music (music 1; the "Compose music" API reference, read on 3 Dec 2026): a prompt (English gives the best result for styles, other
/// languages are taken), <c>music_length_ms</c> 3 000–600 000, <c>force_instrumental</c>; a negative style only in a composition plan, and a
/// seed cannot go with a prompt, so it declares no settings.
/// </summary>
public sealed class ElevenMusicModel(CatalogModel catalog) : MusicModelBase(catalog)
{
    private static readonly MusicAbilities Facts = new(ElevenLabsMusicGenerator.MaxMs / 1000, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.AnyLanguage);

    /// <inheritdoc />
    public override IMusicAbilities Abilities => Facts;

    /// <inheritdoc />
    protected override void Declare()
    {
        // No settings: with a prompt the API takes only the length and whether it is instrumental.
    }
}
