using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// Music made for the video by a music model (0.1.46, C5). Music 3 (3 Dec 2026; TODO "video sayfası müziği" (4)): one source for the local and
/// the online models (until then one source each, with a check that the model fitted its source), chosen from the one list of the "Müzik
/// üret" page and asked with its prompt form (<see cref="VideoMusic.Form"/>). Its model must be chosen (no default model); before anything is
/// paid for the model is checked to be in the catalog, installed (never installed here, rule 18) and, online, with a key
/// (<see cref="IMusicProducer.ReadyAsync"/>); the piece itself is made after the narration by the music step. Anything missing stops the
/// video with <c>music</c>. The price is the model's (<see cref="IMusicProducer.Estimate"/>). Music 4 (3 Dec 2026; TODO "Müzik üretimi" (6)):
/// the prepared music carries the model's guide for the coding model (<see cref="IVideoMusicGuides"/>, with the profile's form: whether the
/// piece sings), so the call that writes the music hints asks the piece in the model's own terms.
/// </summary>
public sealed class GeneratedMusicSource(IMusicGenerators generators, IMusicProducer producer, IVideoMusicGuides guides, ILogger<GeneratedMusicSource> logger)
    : MusicSourceHandlerBase
{
    /// <inheritdoc />
    public override MusicSource Source => MusicSource.Generate;

    /// <inheritdoc />
    public override int Order => 4;

    /// <inheritdoc />
    public override MusicInputs Inputs => MusicInputs.Levels | MusicInputs.Model;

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
    /// Planned as the piece is made (review of music 2: the one rule, <see cref="IMusicProducer.Sung"/>): the form's words, or words a model
    /// writes itself when the form is not instrumental, are sung once, in one piece.
    /// </remarks>
    public override decimal EstimateUsd(VideoMusic music, double videoSeconds) =>
        Model(music) is { } model ? producer.Estimate(model, videoSeconds, producer.Sung(model, music.Form.Instrumental, music.Form.Lyrics)).Usd : 0;

    /// <inheritdoc />
    public override async Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(music);
        if (generators.Find(music.Generator) is not { } model)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The profile's music model {Model} is not known; the video is stopped",
                music.Generator.Length > 0 ? music.Generator : "(none)");
            throw new VideoException("No music model is chosen for the generated music.") { Code = "music" };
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

        var guide = await guides.ForAsync(model, music.Form, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Background music: made by {Model} after the narration{Guide}", ModelBase.KeyOf(model),
            guide is null ? string.Empty : "; the coding model gets its guide");
        return new PreparedMusic(string.Empty, 0, new AssetEntry { Kind = AssetKinds.Music }) { Automatic = true, Generate = resolved, Guide = guide };
    }

    /// <inheritdoc />
    protected override string GeneratorOf(MusicFormValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.Model;
    }
}
