namespace TMConcept.Core.Videos;

/// <summary>
/// The quality report of a version folder (F11 + F14, 0.1.50; 0.1.88, big classes 3: was in <see cref="VideoAssembler"/>, the reading one of
/// its public statics).
/// </summary>
public interface IQualityReportFile
{
    /// <summary>
    /// Writes <paramref name="report"/> and its sheets into <paramref name="versionFolder"/>'s <see cref="VideoFolders.Quality"/> folder (a
    /// folder left by an earlier run of the same version is replaced). Nothing without a report; a file that cannot be written is logged.
    /// </summary>
    Task KeepAsync(QualityReport? report, string versionFolder, CancellationToken cancellationToken);

    /// <summary>The quality report of a version folder; null when it has none or it cannot be read (logged).</summary>
    Task<QualityReport?> ReadAsync(string versionFolder, CancellationToken cancellationToken);
}
