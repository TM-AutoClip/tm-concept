using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicRequestComposer" />
/// <remarks>
/// The words are read by the container's <see cref="IMusicLyricsReader"/>, the one the page's words box colours them with (review of music 2);
/// the plan and the price are the producer's (<see cref="IMusicProducer.Estimate"/>), the same the page's estimate and a video's estimate show.
/// </remarks>
public sealed class MusicRequestComposer(IMusicProducer producer, IMusicLyricsReader reader) : IMusicRequestComposer
{
    /// <inheritdoc />
    public IComposedMusic Compose(ResolvedModel model, IMusicPromptForm form, IMusicTagNames names, double seconds, string outputFolder, int seed, int? fallbackBpm)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentException.ThrowIfNullOrEmpty(outputFolder);
        var music = producer.Model(model.Model)
            ?? throw new MusicGenerationException("The music model is not installed: " + model.Model.Name) { Code = MusicFailure.Missing };

        // The words decide the plan as they decide the piece (sung once, one piece); the planned length goes into the prompt of a model that
        // reads it there (Lyria 3.5), so the prompt is composed once the plan is known.
        var estimate = producer.Estimate(model.Model, seconds, music.Compose(form, names, 0, reader).Sung);
        var composed = music.Compose(form, names, estimate.Seconds, reader);
        var request = new MusicGenerationRequest(model, composed.Text, estimate.Seconds, composed.Bpm ?? fallbackBpm, !composed.Sung, outputFolder, seed,
            composed.Lyrics)
        {
            Negative = composed.Negative,
            LyricsLanguage = composed.LyricsLanguage,
        };
        return new ComposedMusic(request, composed, estimate);
    }
}
