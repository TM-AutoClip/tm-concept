namespace TMConcept.Core.Videos;

/// <summary>The quality report (F11 + F14, 0.1.50) and its sheets in the quality folder of a version (a version folder step, 0.1.88).</summary>
public sealed class QualityKeepStep(IQualityReportFile reports) : IAssemblyStep
{
    /// <inheritdoc />
    public Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return reports.KeepAsync(assembly.Save.Quality, assembly.Folder, cancellationToken);
    }
}
