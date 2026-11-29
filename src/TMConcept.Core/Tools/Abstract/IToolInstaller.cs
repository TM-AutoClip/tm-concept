namespace TMConcept.Core.Tools;

/// <summary>
/// The tool installer's own work beside finding a tool (<see cref="IToolLocator"/>): the pinned archives, the download and install folders,
/// the install itself and the system copies. Only the components and the parts that pick an archive take this (S4, B13).
/// </summary>
public interface IToolInstaller : IToolLocator
{
    /// <summary>The pinned archive of a tool on this computer, or <c>null</c>.</summary>
    ToolArchive? Archive(ToolKind tool);

    /// <summary>Uses a suitable Node.js of the system (checked by the caller: version and npm); null forgets it.</summary>
    void UseSystemNode(string? executable);

    /// <summary>A program on the PATH, or null.</summary>
    string? FindProgram(string name);

    /// <summary>A tool's own folder (<c>tools/&lt;name&gt;</c>) that holds its versions and its markers.</summary>
    string ToolRoot(ToolKind tool);

    /// <summary>Where a tool's pinned archive is downloaded; null when this computer has no download for it.</summary>
    string? DownloadFile(ToolKind tool);

    /// <summary>Installs a tool (only after the user agreed; <paramref name="agreed"/> must be true).</summary>
    Task<ToolStatus> InstallAsync(ToolKind tool, bool agreed, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
