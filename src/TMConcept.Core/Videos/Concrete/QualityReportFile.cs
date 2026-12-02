using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>The quality report of a version folder (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>).</summary>
public sealed class QualityReportFile(IRunFolders folders, ILogger<QualityReportFile> logger) : IQualityReportFile
{
    /// <inheritdoc />
    public async Task KeepAsync(QualityReport? report, string versionFolder, CancellationToken cancellationToken)
    {
        var target = Path.Combine(versionFolder, VideoFolders.Quality);
        folders.TryDelete(target);
        if (report is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(target);
            foreach (var file in report.Files.Where(File.Exists))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), overwrite: true);
            }

            await File.WriteAllTextAsync(Path.Combine(target, VideoFolders.QualityReportFile), JsonSerializer.Serialize(report, CoreJsonContext.Default.QualityReport),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The quality report was not written");
        }
    }

    /// <inheritdoc />
    public async Task<QualityReport?> ReadAsync(string versionFolder, CancellationToken cancellationToken)
    {
        var file = Path.Combine(versionFolder, VideoFolders.Quality, VideoFolders.QualityReportFile);
        if (!File.Exists(file))
        {
            return null;
        }

        try
        {
            await using var stream = File.OpenRead(file);
            return await JsonSerializer.DeserializeAsync(stream, CoreJsonContext.Default.QualityReport, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // 0.1.77 log sweep: no silent catch.
            logger.LogWarning(ex, "The quality report of a version could not be read ({File}); it is not shown", VideoFolders.QualityReportFile);
            return null;
        }
    }
}
