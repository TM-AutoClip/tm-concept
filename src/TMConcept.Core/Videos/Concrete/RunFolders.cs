using Microsoft.Extensions.Logging;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The folders of a video run (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>). A folder or file that cannot be
/// removed yet is logged and left for the start-up clean-up.
/// </summary>
public sealed class RunFolders(ILogger<RunFolders> logger) : IRunFolders
{
    /// <summary>The start of a rejected code's file name in a work folder (kept for reading until the start-up clean-up).</summary>
    public const string Rejected = "rejected-";

    /// <inheritdoc />
    public void TryDelete(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A process that was just killed can hold a file for a moment; the start-up clean-up removes it later.
            logger.LogWarning(ex, "A work folder could not be removed yet");
        }
    }

    /// <inheritdoc />
    public void TryDeleteFile(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "A file of a failed video could not be removed");
        }
    }

    /// <inheritdoc />
    public void CopyProject(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)), overwrite: true);
        }

        // tmp/ holds the engine's frame cache and Node's temporary files; node_modules is never in a project (packages resolve from
        // the engine folder) but is skipped all the same. The template's fonts are the app's own files, placed again at every render.
        foreach (var folder in Directory.EnumerateDirectories(from).Where(d => Path.GetFileName(d) is not ("tmp" or "node_modules" or VideoFontFiles.Folder)))
        {
            CopyProject(folder, Path.Combine(to, Path.GetFileName(folder)));
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// The version folder this run created is removed, and the concept's folder when nothing else is in it; in an existing folder only what
    /// the run wrote.
    /// </remarks>
    public void CleanFailed(string work, VersionTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.Folder is { } folder)
        {
            if (target.Created)
            {
                TryDelete(folder);
                var parent = Path.GetDirectoryName(folder);
                if (parent is not null && Directory.Exists(parent) && !Directory.EnumerateFileSystemEntries(parent).Any())
                {
                    TryDelete(parent);
                }
            }
            else
            {
                foreach (var name in new[] { VideoFolders.SubtitlesFile, VideoFolders.NarrationFile, VideoFolders.VideoFile, VideoFolders.ThumbnailFile, VideoFolders.ScriptFile })
                {
                    TryDeleteFile(Path.Combine(folder, name));
                }

                TryDelete(Path.Combine(folder, VideoFolders.Source));
                TryDelete(Path.Combine(folder, VideoFolders.Audio));
                TryDelete(Path.Combine(folder, VideoFolders.Checks));
            }
        }

        if (!Directory.Exists(work))
        {
            return;
        }

        if (!Directory.EnumerateFiles(work, Rejected + "*.txt").Any())
        {
            TryDelete(work);
            return;
        }

        foreach (var entry in Directory.EnumerateFileSystemEntries(work).Where(e => !Path.GetFileName(e).StartsWith(Rejected, StringComparison.Ordinal)))
        {
            if (Directory.Exists(entry))
            {
                TryDelete(entry);
            }
            else
            {
                TryDeleteFile(entry);
            }
        }
    }

    /// <inheritdoc />
    public void KeepSources(string project, string version, IReadOnlyList<SpeechClip?> clips)
    {
        ArgumentNullException.ThrowIfNull(clips);
        CopyProject(project, Path.Combine(version, VideoFolders.Source));
        foreach (var clip in clips.OfType<SpeechClip>())
        {
            var audio = Path.Combine(version, VideoFolders.Audio);
            Directory.CreateDirectory(audio);
            File.Copy(clip.File, Path.Combine(audio, Path.GetFileName(clip.File)), overwrite: true);
        }
    }
}
