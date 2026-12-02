using TMConcept.Core.Tools;

namespace TMConcept.Engines.Images;

/// <summary>One weights file of a local image model and what sd-cli does with it.</summary>
public interface IImageModelFile
{
    /// <summary>What the file is to sd-cli.</summary>
    ImageFileRole Role { get; }

    /// <summary>The pinned download.</summary>
    ToolArchive File { get; }
}
