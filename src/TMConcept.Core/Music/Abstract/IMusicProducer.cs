using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// Makes one piece with a music model, the same way for the "Müzik üret" page (<see cref="IMusicMaker"/>) and a video's music step (S2, 28 Nov
/// 2026; until then each had its own copy of "find the generator, is it ready, resolve the key, run, name the failure"). Every failure is a
/// <see cref="MusicGenerationException"/>: <see cref="MusicFailure.Missing"/> when the model has no generator or is not installed,
/// <see cref="MusicFailure.Key"/> when an online model has no working key (the <see cref="ModelNotReadyException"/> is its inner exception),
/// and whatever <see cref="IMusicPieceRunner"/> names while the piece is made. A cancellation stays a cancellation.
/// </summary>
public interface IMusicProducer
{
    /// <summary>
    /// The length asked of <paramref name="model"/> for <paramref name="seconds"/> and its price (<see cref="IAudioGenerator.Estimate"/>); a model
    /// without a generator is <see cref="MusicEstimate"/> of the asked seconds at no price (it cannot be made, the start refuses it).
    /// </summary>
    MusicEstimate Estimate(CatalogModel model, double seconds);

    /// <summary>
    /// The model with the key it is called with, checked before anything is paid for: it has a generator, is installed (files only; never
    /// installed here, rule 18) and, online, has a working key.
    /// </summary>
    Task<ResolvedModel> ReadyAsync(CatalogModel model, CancellationToken cancellationToken);

    /// <summary>
    /// Makes <paramref name="request"/> with its model's generator through <see cref="IMusicPieceRunner"/> (a local model under the graphics
    /// card's lock); the request's <see cref="MusicGenerationRequest.Progress"/> gets how far it is.
    /// </summary>
    Task<GeneratedMusic> ProduceAsync(MusicGenerationRequest request, CancellationToken cancellationToken);
}
