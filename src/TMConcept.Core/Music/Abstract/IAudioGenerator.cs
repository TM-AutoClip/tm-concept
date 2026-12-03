using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// Makes sound for a concept (0.1.46, C5; one contract for music and sound effects since S8 of 29 Nov 2026): the local models (ACE-Step 1.5
/// through rakkase, the local families, the app's own composer) or an online model (Google Lyria, ElevenLabs Music). One per provider or
/// family, registered in DI; <see cref="IMusicGenerators"/> picks the one of a model. Every generator derives from
/// <see cref="AudioGeneratorBase"/> (the shared length and price rules); the online ones from <see cref="OnlineAudioGeneratorBase"/>.
/// </summary>
public interface IAudioGenerator
{
    /// <summary>What it makes (music, sound effects or both).</summary>
    AudioKind Kinds { get; }

    /// <summary>Whether it makes <paramref name="kind"/> with <paramref name="model"/> (a catalog entry of that capability).</summary>
    bool Handles(CatalogModel model, AudioKind kind);

    /// <summary>
    /// The music model of <paramref name="model"/>, one of the models it makes (music 1, 2 Dec 2026): what it can do and its own settings, from
    /// the model's sealed class. Throws <see cref="ArgumentException"/> for a model it does not make.
    /// </summary>
    IMusicModel Model(CatalogModel model);

    /// <summary>Whether <paramref name="model"/> can be used now (a local model: its components installed; files only, no process).</summary>
    bool Ready(CatalogModel model);

    /// <summary>
    /// Makes the piece into <see cref="MusicGenerationRequest.OutputFolder"/> (network or a local process). A failure throws
    /// <see cref="MusicGenerationException"/> (an online provider's error may come as its own exception).
    /// </summary>
    Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// The length of ONE piece asked of <paramref name="model"/> for <paramref name="seconds"/> and its price (S2, 28 Nov 2026; music 1: at most
    /// the model's longest, <see cref="IMusicAbilities.MaxSeconds"/>; a longer length is several pieces, <see cref="IMusicProducer.Estimate"/>
    /// adds them up). Pure: no network, no file.
    /// </summary>
    MusicEstimate Estimate(CatalogModel model, double seconds);
}
