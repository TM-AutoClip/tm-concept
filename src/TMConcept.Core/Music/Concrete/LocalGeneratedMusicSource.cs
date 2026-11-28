using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Music;

/// <summary>Music made for the video by a local model (0.1.46, C5: ACE-Step 1.5 and the families of 28 Nov 2026), under the graphics card's lock.</summary>
public sealed class LocalGeneratedMusicSource(IMusicGenerators generators, IMusicProducer producer, ILogger<LocalGeneratedMusicSource> logger)
    : GeneratedMusicSourceBase(generators, producer, logger)
{
    /// <inheritdoc />
    public override MusicSource Source => MusicSource.GenerateLocal;

    /// <inheritdoc />
    public override int Order => 3;

    /// <inheritdoc />
    public override MusicInputs Inputs => MusicInputs.Levels | MusicInputs.LocalModel;

    /// <inheritdoc />
    protected override bool Fits(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Provider == ModelProviders.Local;
    }

    /// <inheritdoc />
    protected override string ModelKey(MusicFormValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.LocalModel;
    }
}
