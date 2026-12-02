using TMConcept.Core.Hardware;
using TMConcept.Core.Tools;

namespace TMConcept.Engines.Images;

/// <summary>A local image model: its id, name, files and memory class.</summary>
public interface ILocalImageModel
{
    /// <summary>The model's id (kept in the settings).</summary>
    string Id { get; }

    /// <summary>The name shown.</summary>
    string Name { get; }

    /// <summary>The family of models that share one way of running.</summary>
    string Family { get; }

    /// <summary>The memory class it runs in comfortably.</summary>
    VramTier Tier { get; }

    /// <summary>Every file to download.</summary>
    IReadOnlyList<ToolArchive> Files { get; }

    /// <summary>The diffusion (or full) model file.</summary>
    ToolArchive Diffusion { get; }

    /// <summary>The size of every file together.</summary>
    long TotalBytes { get; }
}
