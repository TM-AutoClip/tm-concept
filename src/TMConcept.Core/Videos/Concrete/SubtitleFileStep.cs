using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>The subtitles of a version as an SRT file (a version folder step, <see cref="IAssemblyStep"/>; 0.1.88, was in the video assembler).</summary>
public sealed class SubtitleFileStep : IAssemblyStep
{
    /// <inheritdoc />
    public async Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        await File.WriteAllTextAsync(Path.Combine(assembly.Folder, VideoFolders.SubtitlesFile), SubtitleBuilder.Srt(assembly.Timing.Cues), cancellationToken)
            .ConfigureAwait(false);
    }
}
