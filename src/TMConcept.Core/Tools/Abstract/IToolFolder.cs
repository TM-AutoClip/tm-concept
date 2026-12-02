namespace TMConcept.Core.Tools;

/// <summary>A pinned tool or model set the app installs into its tools folder: where it goes, whether it is ready, and its install.</summary>
public interface IToolFolder
{
    /// <summary>Its folder under the tools folder.</summary>
    string Folder { get; }

    /// <summary>Whether every file is installed.</summary>
    bool Ready { get; }

    /// <summary>Downloads, checks and unpacks what is missing.</summary>
    Task InstallAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
