using TMConcept.Core.Hardware;
using TMConcept.Engines.Images;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// <see cref="IHardwareSnapshotProvider"/> of this computer: the image build <see cref="ImageBackendSelector"/> chooses now (the card and its
/// class) and the graphics cards <see cref="IGpuInfo"/> found (the Python voices and the app's Ollama models read the same cards).
/// </summary>
public sealed class HardwareSnapshotProvider(IImageBackendSelector backends, IGpuInfo gpu, IImageAccelerationSetting setting)
    : HardwareSnapshotProviderBase(setting)
{
    /// <inheritdoc />
    protected override HardwareSnapshot Read()
    {
        var cards = gpu.Detect();
        return new HardwareSnapshot(backends.Choose(), cards, cards);
    }
}
