using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// The MusicGen models (music 1; Meta's model card and transformers' MusicGen documentation, read on 3 Dec 2026): English descriptions ("will
/// not perform as well in other languages"), no realistic vocals, no negative prompt, at most 30 s a run ("cannot generate more than 30
/// seconds of audio (1503 tokens)"; a longer length is joined from pieces). Settings: the guidance (the checkpoints' <c>generation_config</c>:
/// 3.0, "for best results"), the sampling temperature and top-k (audiocraft's own defaults 1.0 and 250; transformers without them used 50).
/// Music 2: a description with the themes, genre, mood, instruments, tempo and key (MusicGen's training texts carried the tempo and key of
/// the tracks); no negative prompt, so the themes to leave out are not offered.
/// </summary>
public sealed class MusicGenMusicModel(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    private static readonly DescriptionMusicPromptStyle Description = new();

    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly)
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
        Number("guidance", "music.setting.guidance", 1, 10, 0.5, 1, 3.0);
        Number("temperature", "music.setting.temperature", 0.1, 2, 0.05, 2, 1.0);
        Number("top-k", "music.setting.top_k", 10, 500, 10, 0, 250);
    }
}
