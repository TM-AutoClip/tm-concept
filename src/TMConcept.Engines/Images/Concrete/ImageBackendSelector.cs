using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;
using TMConcept.Engines.Tools;

namespace TMConcept.Engines.Images;

/// <summary>
/// Which stable-diffusion.cpp build runs the local image models here, from the "Image acceleration" setting and the graphics cards found.
/// Automatic: an NVIDIA card whose CUDA driver loads → CUDA (Windows; Linux has no CUDA download, so Vulkan); otherwise an NVIDIA, AMD or
/// Intel card with a Vulkan loader → Vulkan; otherwise (no card, or only a virtual or unknown one) the processor. A chosen build that has no download for this computer (CUDA on Linux) falls back to the
/// automatic choice. The stable-diffusion.cpp component installs, and the image models wait for, exactly the chosen build's files (the CUDA
/// build with its CUDA runtime libraries): an AMD card got the CUDA build in 0.1.15 and sd-cli ended with 0xC0000135 (DLL missing).
/// What differs between the builds is in their own classes (<see cref="IImageBackend"/>, 0.1.84); a build missing from the container stops
/// the selector at its first use with an error naming it.
/// </summary>
public sealed class ImageBackendSelector(IGpuInfo gpu, IImageAccelerationSetting setting, IToolInstaller tools, IEnumerable<IImageBackend> backends)
    : IImageBackendSelector
{
    /// <summary>Every tool of every build (their folders are shown and removed together).</summary>
    public static readonly IReadOnlyList<ToolKind> AllTools =
        [ToolKind.ImageRuntime, ToolKind.ImageRuntimeCuda, ToolKind.ImageRuntimeVulkan, ToolKind.ImageRuntimeCpu];

    private readonly IReadOnlyList<IImageBackend> _backends = Checked(backends);

    /// <inheritdoc />
    public ImageBackendChoice Choose() => Choose(setting.Value, gpu.Detect(), Available);

    /// <inheritdoc />
    public ImageBackendChoice Automatic() => Choose(ImageAcceleration.Automatic, gpu.Detect(), Available);

    /// <inheritdoc />
    public bool Available(ImageBackend backend) => Tools(backend).All(t => tools.Archive(t) is not null);

    /// <inheritdoc />
    public IImageBackend Of(ImageBackend backend) => _backends.First(b => b.Kind == backend);

    /// <inheritdoc />
    public IReadOnlyList<ToolKind> Tools(ImageBackend backend) => Of(backend).Tools;

    /// <inheritdoc />
    public ImageBackendChoice Choose(ImageAcceleration setting, GpuReport report, Func<ImageBackend, bool> available)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(available);
        var wanted = _backends.FirstOrDefault(b => b.Setting == setting);
        var backend = wanted is not null && available(wanted.Kind) ? wanted : AutomaticFor(report, available);
        return new ImageBackendChoice(backend.Kind, setting, backend.Device(report));
    }

    // The first build (by its order) that suits the computer and has a download here; the processor build in the end, download or not.
    private IImageBackend AutomaticFor(GpuReport report, Func<ImageBackend, bool> available) =>
        _backends.First(b => b.IsFallback || (b.SuitsAutomatically(report) && available(b.Kind)));

    private static List<IImageBackend> Checked(IEnumerable<IImageBackend> backends)
    {
        ArgumentNullException.ThrowIfNull(backends);
        var all = backends.OrderBy(b => b.AutomaticOrder).ToList();
        foreach (var kind in Enum.GetValues<ImageBackend>())
        {
            var count = all.Count(b => b.Kind == kind);
            if (count != 1)
            {
                throw new InvalidOperationException($"The image build {kind} is registered {count} times; every build needs exactly one class.");
            }
        }

        if (!all.Any(b => b.IsFallback))
        {
            throw new InvalidOperationException("No image build is the fallback of the automatic choice.");
        }

        return all;
    }
}
