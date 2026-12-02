namespace TMConcept.Core.Hardware;

/// <summary>The read side of <see cref="GpuReport"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IGpuReport
{
    /// <summary>The graphics cards (largest memory first is not guaranteed).</summary>
    IReadOnlyList<GpuAdapter> Adapters { get; }

    /// <summary>Whether the NVIDIA CUDA driver library loads (Windows nvcuda.dll, Linux libcuda.so.1).</summary>
    bool CudaDriver { get; }

    /// <summary>Whether the Vulkan loader loads (Windows vulkan-1.dll, Linux libvulkan.so.1).</summary>
    bool VulkanLoader { get; }

    /// <summary>The CUDA driver's version and its cards' compute capability (<see cref="CudaDetails.Unknown"/> when not asked or no driver).</summary>
    CudaDetails Cuda { get; }
}
