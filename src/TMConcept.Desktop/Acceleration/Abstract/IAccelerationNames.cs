using TMConcept.Core.Hardware;

namespace TMConcept.Desktop.Acceleration;

/// <summary>
/// The words of the graphics card settings in the interface language (big classes 2: one place; General settings and the model picker's note
/// each had their own copy of the build's key): Image acceleration, the build that runs the local image models, Text recognition and what
/// Automatic picks on this computer.
/// </summary>
public interface IAccelerationNames
{
    /// <summary>An "Image acceleration" setting ("Automatic", "NVIDIA CUDA", "Vulkan (AMD, Intel, NVIDIA)", "Processor (CPU)").</summary>
    string Of(ImageAcceleration value);

    /// <summary>A build of the local image models (the same words as its setting).</summary>
    string Of(ImageBackend backend);

    /// <summary>A "Text recognition" setting (0.1.27).</summary>
    string Of(OcrAcceleration value);

    /// <summary>"Automatic choice on this computer: AMD Radeon RX 7800 XT · 16 GB → Vulkan (AMD, Intel, NVIDIA)".</summary>
    string Detected(ImageBackendChoice choice);
}
