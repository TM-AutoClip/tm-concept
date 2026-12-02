using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;

namespace TMConcept.Engines.Images;

/// <summary>Which stable-diffusion.cpp build runs the local image models here, from the "Image acceleration" setting and the cards found.</summary>
public interface IImageBackendSelector
{
    /// <summary>The build chosen now (the setting is read each time: a change applies to the next image).</summary>
    ImageBackendChoice Choose();

    /// <summary>What <see cref="ImageAcceleration.Automatic"/> chooses on this computer (shown next to the setting).</summary>
    ImageBackendChoice Automatic();

    /// <summary>Whether this computer has a download of every file of <paramref name="backend"/>.</summary>
    bool Available(ImageBackend backend);

    /// <summary>The build of <paramref name="backend"/>.</summary>
    IImageBackend Of(ImageBackend backend);

    /// <summary>The tools of a build; the first one is sd-cli.</summary>
    IReadOnlyList<ToolKind> Tools(ImageBackend backend);

    /// <summary>The choice for a setting on a computer (<paramref name="available"/>: whether a build has a download here).</summary>
    ImageBackendChoice Choose(ImageAcceleration setting, GpuReport report, Func<ImageBackend, bool> available);
}
