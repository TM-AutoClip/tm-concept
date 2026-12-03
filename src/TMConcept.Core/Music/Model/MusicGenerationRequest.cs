using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// What to make (0.1.46, C5): the model with its key, the prompt (the video's from <see cref="MusicPromptBuilder"/>, the music page's from the
/// model's <see cref="IMusicModel.Compose"/>), the length asked for (a model with
/// a fixed piece length ignores it), the tempo when the hints give one, whether it is without words, the folder the piece is written into and
/// a seed (the local model makes the same piece again with the same seed).
/// </summary>
/// <param name="Model">The model and its key.</param>
/// <param name="Prompt">The prompt.</param>
/// <param name="Seconds">The length asked for.</param>
/// <param name="Bpm">The tempo (null = the model chooses).</param>
/// <param name="Instrumental">Without words (the default: nothing sings over the narration).</param>
/// <param name="OutputFolder">An empty folder the piece is written into.</param>
/// <param name="Seed">The seed.</param>
/// <param name="Lyrics">
/// The words to sing, as the user wrote them (28 Nov 2026, only a model that sings them: <see cref="IMusicAbilities.Lyrics"/>); empty =
/// none (an instrumental piece).
/// </param>
public sealed record MusicGenerationRequest(ResolvedModel Model, string Prompt, int Seconds, int? Bpm, bool Instrumental, string OutputFolder, int Seed,
    string Lyrics = "") : IMusicGenerationRequest
{
    /// <summary>
    /// Gets how far the piece is (0.1.61): <see cref="MusicProgress.Unknown"/> when it starts, then a local script's progress lines (the music
    /// page's bar, the video's step row); null = nobody watches.
    /// </summary>
    public IProgress<MusicProgress>? Progress { get; init; }

    /// <summary>
    /// The model's setting values (music 1): the music page's panel passes what it shows; null = the values saved for the model (the video's
    /// music step), read by <see cref="IMusicProducer"/> before the piece is made, so a generator always gets them set.
    /// </summary>
    public IMusicSettingValues? Settings { get; init; }

    /// <summary>The negative prompt (music 2; the model's <see cref="IMusicModel.Compose"/> fills it only for a model that takes one); empty = none.</summary>
    public string Negative { get; init; } = string.Empty;

    /// <summary>The language the words are sung in (music 2, ISO 639-1); empty = not said.</summary>
    public string LyricsLanguage { get; init; } = string.Empty;
}
