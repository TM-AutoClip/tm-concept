using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// The MAGNeT models (music 1; the MAGNeT model card and audiocraft's <c>magnet.py</c>, read on 3 Dec 2026): English descriptions, no vocals,
/// no negative prompt; each checkpoint makes exactly its own length (10 or 30 s, its <c>segment_duration</c>; the piece is cut, a longer
/// length is joined from pieces). Settings: audiocraft's <c>set_generation_params</c> with its defaults (temperature 3.0, top-p 0.9, the
/// guidance coefficient falling from 10 to 1 over the decoding steps). Music 2: the same description as MusicGen (the same text encoder and
/// training data): themes, genre, mood, instruments, tempo and key.
/// </summary>
public sealed class MagnetMusicModel(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    private static readonly DescriptionMusicPromptStyle Description = new();

    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, variant.MaxSeconds, MusicLengthKind.Fixed, MusicAbilities.EnglishOnly)
    {
        Fields = MusicAbilities.Described | MusicPromptField.Tempo | MusicPromptField.Key,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Description;

    /// <inheritdoc />
    protected override void Declare()
    {
        Number("temperature", "music.setting.temperature", 0.5, 6, 0.5, 1, 3.0);
        Number("top-p", "music.setting.top_p", 0.5, 1, 0.05, 2, 0.9);
        Number("max-cfg", "music.setting.max_cfg", 1, 20, 0.5, 1, 10);
        Number("min-cfg", "music.setting.min_cfg", 0, 5, 0.5, 1, 1);
    }
}
