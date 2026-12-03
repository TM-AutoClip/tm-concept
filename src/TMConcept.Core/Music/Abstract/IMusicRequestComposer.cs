using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// What a piece is asked with, in one place for the "Müzik üret" page (<see cref="IMusicMaker"/>) and a video's music step (music 3, 3 Dec
/// 2026; until then the video built its own prompt beside the page's): the model's length plan (whether it sings decides it: sung once, one
/// piece), then the model's own <see cref="IMusicModel.Compose"/> with the planned length (a model that reads its length in the prompt is asked
/// it there), then the request with the composed text, negative prompt, words and their language.
/// </summary>
public interface IMusicRequestComposer
{
    /// <summary>
    /// The request for <paramref name="form"/> made by <paramref name="model"/>: <paramref name="seconds"/> asked, the piece written into
    /// <paramref name="outputFolder"/> with <paramref name="seed"/>; <paramref name="names"/> are the on-screen names of the words' tags;
    /// <paramref name="fallbackBpm"/> goes to the request when the model is asked no tempo in its prompt (a reference sound's or the scene plan's
    /// tempo; null = none). A model without a generator is a <see cref="MusicGenerationException"/> (<see cref="MusicFailure.Missing"/>).
    /// </summary>
    IComposedMusic Compose(ResolvedModel model, IMusicPromptForm form, IMusicTagNames names, double seconds, string outputFolder, int seed, int? fallbackBpm);
}
