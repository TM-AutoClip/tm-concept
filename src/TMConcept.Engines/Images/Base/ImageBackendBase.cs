using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;
using TMConcept.Engines.Hardware;

namespace TMConcept.Engines.Images;

/// <summary>
/// What the stable-diffusion.cpp builds share: a GPU build by default (on a card, not the fallback) whose missing driver is a Vulkan driver
/// (the CUDA build names NVIDIA's driver instead).
/// </summary>
public abstract class ImageBackendBase : IImageBackend
{
    /// <inheritdoc />
    public abstract ImageBackend Kind { get; }

    /// <inheritdoc />
    public abstract ImageAcceleration Setting { get; }

    /// <inheritdoc />
    public abstract IReadOnlyList<ToolKind> Tools { get; }

    /// <inheritdoc />
    public abstract string BuildName { get; }

    /// <inheritdoc />
    public abstract string ComponentLabel { get; }

    /// <inheritdoc />
    public virtual bool OnCard => true;

    /// <inheritdoc />
    public abstract int AutomaticOrder { get; }

    /// <inheritdoc />
    public virtual bool IsFallback => false;

    /// <inheritdoc />
    public virtual string DriverMissing =>
        $"The {BuildName} build is chosen, but no Vulkan driver is installed on this computer. Update the graphics driver, or choose Processor under Settings → General → Image acceleration.";

    /// <inheritdoc />
    public abstract bool SuitsAutomatically(GpuReport report);

    /// <inheritdoc />
    public abstract GpuAdapter? Device(GpuReport report);

    /// <inheritdoc />
    public abstract bool DriverLoads(IComputeRuntimeProbe probe);
}
