using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Music;

/// <summary>Music made for the video by an online model (0.1.46, C5: Google Lyria, ElevenLabs Music); its price is the video's "music" cost line.</summary>
public sealed class OnlineGeneratedMusicSource(IMusicGenerators generators, IMusicProducer producer, ILogger<OnlineGeneratedMusicSource> logger)
    : GeneratedMusicSourceBase(generators, producer, logger)
{
    /// <inheritdoc />
    public override MusicSource Source => MusicSource.GenerateOnline;

    /// <inheritdoc />
    public override int Order => 4;

    /// <inheritdoc />
    public override MusicInputs Inputs => MusicInputs.Levels | MusicInputs.OnlineModel;

    /// <inheritdoc />
    protected override bool Fits(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Provider != ModelProviders.Local;
    }

    /// <inheritdoc />
    protected override string ModelKey(MusicFormValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.OnlineModel;
    }
}
