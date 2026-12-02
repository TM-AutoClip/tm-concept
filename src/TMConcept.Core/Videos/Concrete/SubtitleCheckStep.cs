using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Videos;

/// <summary>
/// The sentences to listen to (<see cref="SubtitleTimingStep.CheckText"/>) in the checks folder of a version when there are any (a
/// version folder step, 0.1.88; after the motion check, which starts that folder afresh). A file that cannot be written is logged; the video
/// is kept.
/// </summary>
public sealed class SubtitleCheckStep(ILogger<SubtitleCheckStep> logger) : IAssemblyStep
{
    /// <inheritdoc />
    public async Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var text = SubtitleTimingStep.CheckText(assembly.Timing.Sentences);
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            var checks = Path.Combine(assembly.Folder, VideoFolders.Checks);
            Directory.CreateDirectory(checks);
            await File.WriteAllTextAsync(Path.Combine(checks, VideoFolders.SubtitleCheckFile), text, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The subtitle check list was not written");
        }
    }
}
