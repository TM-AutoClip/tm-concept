using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;
using TMConcept.Engines.Hardware;

namespace TMConcept.Engines.Images;

/// <summary>
/// The processor build: no card and no driver library. Automatic falls back to it when no GPU build suits the computer (no card, or only a
/// virtual or unknown one), even without a download (the component then installs it).
/// </summary>
public sealed class CpuImageBackend : ImageBackendBase
{
    /// <inheritdoc />
    public override ImageBackend Kind => ImageBackend.Cpu;

    /// <inheritdoc />
    public override ImageAcceleration Setting => ImageAcceleration.Cpu;

    /// <inheritdoc />
    public override IReadOnlyList<ToolKind> Tools { get; } = [ToolKind.ImageRuntimeCpu];

    /// <inheritdoc />
    public override string BuildName => "processor";

    /// <inheritdoc />
    public override string ComponentLabel => "CPU";

    /// <inheritdoc />
    public override bool OnCard => false;

    /// <inheritdoc />
    public override int AutomaticOrder => 2;

    /// <inheritdoc />
    public override bool IsFallback => true;

    /// <inheritdoc />
    public override bool SuitsAutomatically(GpuReport report) => true;

    /// <inheritdoc />
    public override GpuAdapter? Device(GpuReport report) => null;

    /// <inheritdoc />
    public override bool DriverLoads(IComputeRuntimeProbe probe) => true;
}
