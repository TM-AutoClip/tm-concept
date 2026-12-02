using TMConcept.Core.Hardware;
using TMConcept.Core.Music;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// What a page load saw of this computer for its model lists (S3, B9; looked at once per load, off the window's thread): the image build and
/// its card (image models), the graphics cards (the Python voices' NVIDIA card; the app's Ollama models), how the local music models fit.
/// A part the page does not need is null and its models get no fit verdict.
/// </summary>
/// <param name="Images">The image build chosen now (the card and its class), for the local image models.</param>
/// <param name="SpeechCards">The graphics cards, for the Python voices (CUDA on an NVIDIA card, else the processor).</param>
/// <param name="AppCards">The graphics cards the app's Ollama would use.</param>
/// <param name="Music">How the local music models fit this card and system.</param>
public sealed record HardwareSnapshot(ImageBackendChoice? Images = null, GpuReport? SpeechCards = null, GpuReport? AppCards = null, LocalMusicCard? Music = null) : IHardwareSnapshot
{
    /// <summary>Only the parts a page uses (0.1.80, B6b: the snapshot is read once for every page; a page without the step sees no verdict).</summary>
    public HardwareSnapshot For(bool images, bool speech, bool appModels) =>
        new(images ? Images : null, speech ? SpeechCards : null, appModels ? AppCards : null, Music);
}
