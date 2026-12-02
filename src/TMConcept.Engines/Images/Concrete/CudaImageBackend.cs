using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;
using TMConcept.Engines.Hardware;

namespace TMConcept.Engines.Images;

/// <summary>
/// The CUDA build (Windows only; Linux has no CUDA download): sd-cli with its CUDA runtime libraries, on the largest NVIDIA card. Automatic
/// takes it first when an NVIDIA card's CUDA driver loads.
/// </summary>
public sealed class CudaImageBackend : ImageBackendBase
{
    /// <inheritdoc />
    public override ImageBackend Kind => ImageBackend.Cuda;

    /// <inheritdoc />
    public override ImageAcceleration Setting => ImageAcceleration.Cuda;

    /// <inheritdoc />
    public override IReadOnlyList<ToolKind> Tools { get; } = [ToolKind.ImageRuntime, ToolKind.ImageRuntimeCuda];

    /// <inheritdoc />
    public override string BuildName => "NVIDIA CUDA";

    /// <inheritdoc />
    public override string ComponentLabel => "NVIDIA CUDA";

    /// <inheritdoc />
    public override int AutomaticOrder => 0;

    /// <inheritdoc />
    public override string DriverMissing =>
        "The NVIDIA CUDA build is chosen, but NVIDIA's driver (CUDA) is not installed on this computer. Choose Automatic or another Image acceleration under Settings → General.";

    /// <inheritdoc />
    public override bool SuitsAutomatically(GpuReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return report.CudaDriver && report.Adapters.Any(a => a.Vendor == GpuVendor.Nvidia);
    }

    /// <inheritdoc />
    public override GpuAdapter? Device(GpuReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return report.Largest(GpuVendor.Nvidia);
    }

    /// <inheritdoc />
    public override bool DriverLoads(IComputeRuntimeProbe probe)
    {
        ArgumentNullException.ThrowIfNull(probe);
        return probe.CudaDriver();
    }
}
