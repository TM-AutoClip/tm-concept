namespace TMConcept.Core.Tools;

/// <summary>
/// Where a downloaded tool is and whether it is ready (the tool installer; parts that only need to find or start a tool take this, not the
/// installer class: S4 of the code layout report, B13).
/// </summary>
public interface IToolLocator
{
    /// <summary>Whether <paramref name="tool"/> is ready and where its main file is.</summary>
    ToolStatus Status(ToolKind tool);

    /// <summary>The executable of a tool, or a <see cref="ToolInstallException"/> (code "missing") that tells the user to install it.</summary>
    string Require(ToolKind tool);

    /// <summary>A sibling program of a tool (ffprobe next to ffmpeg, npm-cli next to node); throws like <see cref="Require"/>.</summary>
    string Sibling(ToolKind tool, string name);

    /// <summary>The folder a tool's pinned version is installed into.</summary>
    string InstallFolder(ToolKind tool);
}
