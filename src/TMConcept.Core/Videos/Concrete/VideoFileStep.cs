namespace TMConcept.Core.Videos;

/// <summary>The muxed video moved into the version folder, where the mux step ends (a version folder step, 0.1.88).</summary>
public sealed class VideoFileStep : IAssemblyStep
{
    /// <inheritdoc />
    public Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        File.Move(assembly.Muxed, assembly.Output, overwrite: true);
        assembly.Steps.Finish(VideoStepKind.Mux);
        return Task.CompletedTask;
    }
}
