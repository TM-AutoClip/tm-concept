using TMConcept.Core.Images;
using TMConcept.Core.Models;

namespace TMConcept.Core.Covers;

/// <summary>
/// The cover picture drawn by the chosen image model (plan 0.1.93): its provider's engine (a local one such as Z-Image, text to image only,
/// or an online one), under a graphics card lease of that model (one local model on the card at a time). An engine that cannot run here
/// (<see cref="IImageEngine.Problem"/>) is found by <see cref="CoverImageSourceBase.Check"/>, which the cover maker calls before the cover text
/// model, so nothing is paid for a cover that cannot be drawn.
/// </summary>
public sealed class GeneratedCoverImageSource(IEnumerable<IImageEngine> images, IGpuCoordinator gpu) : CoverImageSourceBase
{
    private readonly IReadOnlyList<IImageEngine> _images = images.ToList();

    /// <inheritdoc />
    protected override string? Problem(ResolvedModel model) => Engine(model) switch
    {
        null => $"{model.Model.Provider} has no image engine.",
        var engine when engine.Problem(model) is { } problem => $"{model.Model.Name} cannot draw here: {problem.Code}.",
        _ => null,
    };

    /// <inheritdoc />
    protected override async Task<ImageResult> DrawCoreAsync(ImageRequest request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        var engine = Engine(model) ?? throw new CoverException($"{model.Model.Provider} has no image engine.");
        var lease = await gpu.AcquireAsync(model.Model, cancellationToken).ConfigureAwait(false);
        await using var leaseScope = lease.ConfigureAwait(false);
        return await engine.GenerateAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private IImageEngine? Engine(ResolvedModel model) => _images.FirstOrDefault(e => e.Code == model.Model.Provider);
}
