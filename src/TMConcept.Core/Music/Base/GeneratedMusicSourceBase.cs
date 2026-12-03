using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// Music made for the video by a music model (0.1.46, C5): its model must be chosen; before anything is paid for the model is checked to be in
/// the catalog, of this source (<see cref="Fits"/>), installed (never installed here, rule 18) and with a key (an online model,
/// <see cref="IMusicProducer.ReadyAsync"/>); the piece itself is made after the narration by the music step. Anything missing stops the video
/// with <c>music</c>. The price is the model's (<see cref="IMusicProducer.Estimate"/>).
/// </summary>
public abstract class GeneratedMusicSourceBase(IMusicGenerators generators, IMusicProducer producer, ILogger logger) : MusicSourceHandlerBase
{
    /// <inheritdoc />
    public override IEnumerable<VideoStyleProblem> Check(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        return string.IsNullOrWhiteSpace(music.Generator) ? [VideoStyleProblem.MusicModelMissing] : [];
    }

    /// <inheritdoc />
    public override CatalogModel? Model(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        return generators.Find(music.Generator);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Review of music 2: planned as the piece is made: a video's music carries no words, but a model that writes its own sings when the music
    /// is not instrumental (one piece; <see cref="IMusicProducer.Sung"/>).
    /// </remarks>
    public override decimal EstimateUsd(VideoMusic music, double videoSeconds) =>
        Model(music) is { } model ? producer.Estimate(model, videoSeconds, producer.Sung(model, music.Instrumental, string.Empty)).Usd : 0;

    /// <inheritdoc />
    public override async Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(music);
        if (generators.Find(music.Generator) is not { } model)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The template's music model {Model} is not known; the video is stopped",
                music.Generator.Length > 0 ? music.Generator : "(none)");
            throw new VideoException("No music model is chosen for the generated music.") { Code = "music" };
        }

        if (!Fits(model))
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The template's music model {Model} does not fit its source {Source}; the video is stopped",
                ModelBase.KeyOf(model), music.Source);
            throw new VideoException("The music model does not fit the music source: " + model.Name) { Code = "music" };
        }

        ResolvedModel resolved;
        try
        {
            resolved = await producer.ReadyAsync(model, cancellationToken).ConfigureAwait(false);
        }
        catch (MusicGenerationException ex) when (ex.InnerException is ModelNotReadyException missing)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The music model {Model} is not ready (no {Missing}); the video is stopped", model.Name, missing.MissingName);
            throw new VideoException(ex.Message, missing) { Code = "music" };
        }
        catch (MusicGenerationException ex)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The music model {Model} is not installed; the video is stopped", model.Name);
            throw new VideoException("The music model is not installed: " + model.Name, ex) { Code = "music" };
        }

        logger.LogInformation("Background music: made by {Model} after the narration", ModelBase.KeyOf(model));
        return new PreparedMusic(string.Empty, 0, new AssetEntry { Kind = AssetKinds.Music }) { Automatic = true, Generate = resolved };
    }

    /// <summary>Whether <paramref name="model"/> belongs to this source (a local model to the local source, an online one to the online source).</summary>
    protected abstract bool Fits(CatalogModel model);

    /// <inheritdoc />
    protected override string GeneratorOf(MusicFormValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return ModelKey(values);
    }

    /// <summary>The form's model key of this source.</summary>
    protected abstract string ModelKey(MusicFormValues values);
}
