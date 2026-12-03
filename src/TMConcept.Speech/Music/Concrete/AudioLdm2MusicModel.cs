using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// AudioLDM 2, AudioLDM 2 Music and AudioLDM 2 Large (music 1; diffusers' AudioLDM2 documentation, read on 3 Dec 2026): English prompts (the
/// CLAP and Flan-T5 text encoders), a negative prompt that "can significantly improve the quality" ("Low quality."), no singing. The pipeline
/// takes any <c>audio_length_in_s</c> (trained on 10.24 s clips); the app's longest piece is the family model's (30 s, Large 20 s for a 6 GB
/// card) and a longer length is joined from pieces. Settings: the denoising steps (the pipeline's 200 are for DDIM; the script's DPM-Solver++
/// needs about 50), the guidance (the pipeline's default 3.5) and the candidates (<c>num_waveforms_per_prompt</c>: more than one are ranked
/// against the prompt by CLAP and the best is kept; each one more costs a whole piece's time and memory). Music 2: a description of the
/// sound (themes, genre, mood, instruments, a tempo in words), the themes to leave out go into the negative prompt, whose recommended text is
/// the documentation's "Low quality." (until music 2 the script sent it fixed; now the user may write another).
/// </summary>
public sealed class AudioLdm2MusicModel(CatalogModel catalog, LocalMusicVariant variant) : LocalMusicModelBase(catalog, variant)
{
    /// <summary>The negative prompt diffusers' AudioLDM 2 documentation recommends.</summary>
    public const string Negative = "Low quality.";

    private static readonly DescriptionMusicPromptStyle Description = new();

    private readonly MusicAbilities _abilities = new(variant.MaxSeconds, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly)
    {
        NegativePrompt = true,
        RecommendedNegative = Negative,
        Fields = MusicAbilities.Described | MusicPromptField.Exclusions | MusicPromptField.Tempo,
    };

    /// <inheritdoc />
    public override IMusicAbilities Abilities => _abilities;

    /// <inheritdoc />
    protected override IMusicPromptStyle PromptStyle => Description;

    /// <inheritdoc />
    protected override void Declare()
    {
        Number("steps", "music.setting.steps", 10, 200, 5, 0, 50, "music.unit.steps");
        Number("guidance", "music.setting.guidance", 1, 10, 0.5, 1, 3.5);
        Number("candidates", "music.setting.candidates", 1, 3, 1, 0, 1);
    }
}
