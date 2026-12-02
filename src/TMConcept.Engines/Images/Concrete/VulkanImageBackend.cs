using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;
using TMConcept.Engines.Hardware;

namespace TMConcept.Engines.Images;

/// <summary>
/// The Vulkan build, on the largest card. Automatic takes it when a Vulkan loader is there with a card of a known maker (NVIDIA, AMD or
/// Intel): a virtual or unknown adapter (VMware SVGA, a remote desktop's) lists under Vulkan but sd-cli finds no usable device on it or fails
/// in its driver (sd.cpp issues #2101, #2015), and since 16 Nov 2026 a failed image stops the video.
/// </summary>
public sealed class VulkanImageBackend : ImageBackendBase
{
    /// <inheritdoc />
    public override ImageBackend Kind => ImageBackend.Vulkan;

    /// <inheritdoc />
    public override ImageAcceleration Setting => ImageAcceleration.Vulkan;

    /// <inheritdoc />
    public override IReadOnlyList<ToolKind> Tools { get; } = [ToolKind.ImageRuntimeVulkan];

    /// <inheritdoc />
    public override string BuildName => "Vulkan";

    /// <inheritdoc />
    public override string ComponentLabel => "Vulkan";

    /// <inheritdoc />
    public override int AutomaticOrder => 1;

    /// <inheritdoc />
    public override bool SuitsAutomatically(GpuReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return report.VulkanLoader && report.Adapters.Any(a => a.Vendor is GpuVendor.Nvidia or GpuVendor.Amd or GpuVendor.Intel);
    }

    /// <inheritdoc />
    public override GpuAdapter? Device(GpuReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return report.Largest();
    }

    /// <inheritdoc />
    public override bool DriverLoads(IComputeRuntimeProbe probe)
    {
        ArgumentNullException.ThrowIfNull(probe);
        return probe.VulkanLoader();
    }
}
