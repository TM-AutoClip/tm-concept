using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicProducer" />
public sealed class MusicProducer(IMusicGenerators generators, IMusicPieceRunner pieces) : IMusicProducer
{
    /// <inheritdoc />
    public MusicEstimate Estimate(CatalogModel model, double seconds)
    {
        ArgumentNullException.ThrowIfNull(model);
        return generators.For(model)?.Estimate(model, seconds)
            ?? new MusicEstimate(double.IsFinite(seconds) ? Math.Max(0, (int)Math.Ceiling(seconds)) : 0, 0, false);
    }

    /// <inheritdoc />
    public async Task<ResolvedModel> ReadyAsync(CatalogModel model, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (generators.For(model) is null || !generators.Ready(model))
        {
            throw new MusicGenerationException("The music model is not installed: " + model.Name) { Code = MusicFailure.Missing };
        }

        try
        {
            return await generators.ResolveAsync(model, cancellationToken).ConfigureAwait(false);
        }
        catch (ModelNotReadyException ex)
        {
            throw new MusicGenerationException(ex.Message, ex) { Code = MusicFailure.Key };
        }
    }

    /// <inheritdoc />
    public async Task<GeneratedMusic> ProduceAsync(MusicGenerationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var generator = generators.For(request.Model.Model)
            ?? throw new MusicGenerationException("The music model is not installed: " + request.Model.Model.Name) { Code = MusicFailure.Missing };
        return await pieces.RunAsync(generator, request, cancellationToken).ConfigureAwait(false);
    }
}
