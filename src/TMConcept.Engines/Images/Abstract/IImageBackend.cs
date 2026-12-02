using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;
using TMConcept.Engines.Hardware;

namespace TMConcept.Engines.Images;

/// <summary>
/// One stable-diffusion.cpp build (CUDA, Vulkan or processor) with everything that differs between the builds (0.1.84 code layout: one sealed
/// class per build instead of a switch on <see cref="ImageBackend"/> in the selector, the runtime component and the image engine). The
/// selector takes every registered build and orders them by <see cref="AutomaticOrder"/>.
/// </summary>
public interface IImageBackend
{
    /// <summary>The build.</summary>
    ImageBackend Kind { get; }

    /// <summary>The "Image acceleration" setting that asks for this build.</summary>
    ImageAcceleration Setting { get; }

    /// <summary>The tools of the build; the first one is sd-cli.</summary>
    IReadOnlyList<ToolKind> Tools { get; }

    /// <summary>The build's name in error texts ("NVIDIA CUDA", "Vulkan", "processor").</summary>
    string BuildName { get; }

    /// <summary>The build's name next to the component ("NVIDIA CUDA", "Vulkan", "CPU").</summary>
    string ComponentLabel { get; }

    /// <summary>Whether the build runs on a graphics card (the processor build does not).</summary>
    bool OnCard { get; }

    /// <summary>Where the build stands when Automatic picks: the lowest order that suits the computer and has a download wins.</summary>
    int AutomaticOrder { get; }

    /// <summary>Whether Automatic takes this build when nothing before it suits (the processor build: always, even without a download).</summary>
    bool IsFallback { get; }

    /// <summary>The text when the build's driver library does not load (found before anything is paid for).</summary>
    string DriverMissing { get; }

    /// <summary>Whether Automatic may take this build on a computer with <paramref name="report"/>.</summary>
    bool SuitsAutomatically(GpuReport report);

    /// <summary>The card the build runs on; null for the processor build or when none is known.</summary>
    GpuAdapter? Device(GpuReport report);

    /// <summary>Whether the build's driver library loads on this computer (the processor build needs none).</summary>
    bool DriverLoads(IComputeRuntimeProbe probe);
}
