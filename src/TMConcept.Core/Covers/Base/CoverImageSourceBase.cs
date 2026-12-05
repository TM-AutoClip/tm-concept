using TMConcept.Core.Images;
using TMConcept.Core.Models;

namespace TMConcept.Core.Covers;

/// <summary>
/// The part of a cover picture source every source shares (plan 0.1.93): the model is checked (<see cref="Check"/>, also before drawing), the
/// request is checked, the output's folder made, and a source that returns without writing its file is a <see cref="CoverException"/> (never
/// an empty cover). A source adds only why a model cannot draw (<see cref="Problem"/>) and the drawing.
/// </summary>
public abstract class CoverImageSourceBase : ICoverImageSource
{
    /// <inheritdoc />
    public void Check(ResolvedModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (Problem(model) is { } problem)
        {
            throw new CoverException(problem);
        }
    }

    /// <inheritdoc />
    public async Task<ImageResult> DrawAsync(ImageRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Prompt);
        Check(request.Model);
        if (Path.GetDirectoryName(Path.GetFullPath(request.Output)) is { } folder)
        {
            Directory.CreateDirectory(folder);
        }

        var result = await DrawCoreAsync(request, cancellationToken).ConfigureAwait(false);
        return File.Exists(request.Output)
            ? result
            : throw new CoverException($"{request.Model.Model.Name} made no cover picture.");
    }

    /// <summary>Why <paramref name="model"/> cannot draw here, in words for the log; <c>null</c> when it can.</summary>
    protected abstract string? Problem(ResolvedModel model);

    /// <summary>Draws the checked request (its model passed <see cref="Check"/>) into <see cref="ImageRequest.Output"/>.</summary>
    protected abstract Task<ImageResult> DrawCoreAsync(ImageRequest request, CancellationToken cancellationToken);
}
