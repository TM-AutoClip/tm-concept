using TMConcept.Core.Images;
using TMConcept.Core.Models;

namespace TMConcept.Core.Covers;

/// <summary>
/// Draws a cover's picture (plan 0.1.93) with the chosen cover image model: a local one (Z-Image, text to image only) or an online one.
/// Only the picture: the words are the program's (<see cref="ITextLayerRenderer"/>).
/// </summary>
public interface ICoverImageSource
{
    /// <summary>
    /// <see cref="CoverException"/> when <paramref name="model"/> cannot draw here (no engine for its provider, the engine's
    /// <see cref="IImageEngine.Problem"/>). The cover maker asks before the cover text model is called, so a cover that cannot be drawn costs
    /// nothing.
    /// </summary>
    void Check(ResolvedModel model);

    /// <summary>Writes <see cref="ImageRequest.Output"/>; <see cref="CoverException"/> when the model has no engine here or made no file.</summary>
    Task<ImageResult> DrawAsync(ImageRequest request, CancellationToken cancellationToken);
}
