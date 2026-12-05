namespace TMConcept.Core.Images;

/// <summary>
/// Writes a text layer over a picture (plan 0.1.93, the cover's words): a font the program carries (with the Turkish letters), a stroke and a
/// shadow so the words read on any picture, sized from the picture (the same layout at any resolution). The app's renderer draws with
/// SkiaSharp (<c>Engines/Images/Concrete/SkiaTextLayerRenderer</c>).
/// </summary>
public interface ITextLayerRenderer
{
    /// <summary>Writes <see cref="TextLayerRequest.Output"/>; <see cref="InvalidDataException"/> when the background cannot be read.</summary>
    Task RenderAsync(TextLayerRequest request, CancellationToken cancellationToken);
}
