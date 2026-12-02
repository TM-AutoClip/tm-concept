namespace TMConcept.Core.Videos;

/// <summary>
/// The engine project as it rendered and the scene clips of a version, so a later version renders the same code again without a model
/// call (a version folder step, 0.1.88).
/// </summary>
public sealed class SourcesStep(IRunFolders folders) : IAssemblyStep
{
    /// <inheritdoc />
    public Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        folders.KeepSources(assembly.Save.Render.Request.Folder, assembly.Folder, assembly.Save.Clips);
        return Task.CompletedTask;
    }
}
