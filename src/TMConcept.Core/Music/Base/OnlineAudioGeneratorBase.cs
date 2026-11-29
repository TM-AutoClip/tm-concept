using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// An online sound model's generator (S8, 29 Nov 2026; Lyria and ElevenLabs Music had the same two rules each): it makes the music of its
/// provider's catalog entries with <see cref="ModelCapability.Music"/>, and such a model is ready whenever it is one of them (the key is
/// looked for when the model is resolved, not here).
/// </summary>
/// <param name="providerCode">The provider's code in the catalog (<c>google</c>, <c>elevenlabs</c>).</param>
public abstract class OnlineAudioGeneratorBase(string providerCode) : AudioGeneratorBase
{
    /// <inheritdoc />
    public override AudioKind Kinds => AudioKind.Music;

    /// <inheritdoc />
    public override bool Ready(CatalogModel model) => Makes(model);

    /// <inheritdoc />
    protected override bool Makes(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Provider == providerCode && model.Capabilities.HasFlag(ModelCapability.Music);
    }
}
