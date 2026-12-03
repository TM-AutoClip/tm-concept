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
    /// The length made of <paramref name="model"/> for <paramref name="seconds"/> and its price (music 1: every planned piece's
    /// <see cref="IAudioGenerator.Estimate"/> added up, <see cref="MusicEstimate.Pieces"/>); a model without a generator is
    /// <see cref="MusicEstimate"/> of the asked seconds at no price (it cannot be made, the start refuses it). <paramref name="sung"/>: the piece
    /// sings the user's words (review of music 1: words are sung once, so the plan is one piece, as <see cref="ProduceAsync"/> makes it).
    /// </summary>
    MusicEstimate Estimate(CatalogModel model, double seconds, bool sung);

    /// <summary>
    /// Whether a piece of <paramref name="model"/> sings (review of music 2: the one decision for the page, a video's estimate and length, and
    /// <see cref="ProduceAsync"/>): <see cref="IMusicAbilities.Sings"/> of the model, with <paramref name="instrumental"/> and the
    /// <paramref name="words"/> to sing (empty: none; a model that writes its own words still sings, Lyria and ElevenLabs). False for a model
    /// without a generator.
    /// </summary>
    bool Sung(CatalogModel model, bool instrumental, string words);

    /// <summary>
    /// The music model of <paramref name="model"/> as its generator gives it (what it can do, its settings; <see cref="IAudioGenerator.Model"/>);
    /// null when no generator makes it.
    /// </summary>
    IMusicModel? Model(CatalogModel model);

    /// <summary>
    /// The model with the key it is called with, checked before anything is paid for: it has a generator, is installed (files only; never
    /// installed here, rule 18) and, online, has a working key.
    /// </summary>
    Task<ResolvedModel> ReadyAsync(CatalogModel model, CancellationToken cancellationToken);

    /// <summary>
    /// Makes <paramref name="request"/> with its model's generator, the asked length in as many pieces as the model needs (music 1,
    /// <see cref="IMusicPieceSet"/>, each through <see cref="IMusicPieceRunner"/>: a local model under the graphics card's lock) with the
    /// request's setting values or, without them, the model's saved ones; the request's <see cref="MusicGenerationRequest.Progress"/> gets how
    /// far it is.
    /// </summary>
    Task<GeneratedMusic> ProduceAsync(MusicGenerationRequest request, CancellationToken cancellationToken);
}
