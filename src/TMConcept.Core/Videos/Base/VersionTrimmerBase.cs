using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Paths;

namespace TMConcept.Core.Videos;

/// <summary>
/// <see cref="IVersionTrimmer"/>'s common part: the newest check (by the version numbers of the video records that point at the sibling
/// folders, <see cref="VersionFolders.NumberOf"/>; a folder no record points at is ignored, 0.1.76), the kept render input, the marker and the
/// permanent delete through <see cref="IFolderDiscard"/> (only inside the library). Which parts a trim takes is the subclass's
/// (<see cref="TrimmedParts"/>).
/// </summary>
public abstract class VersionTrimmerBase(IFolderDiscard discard, IVideoStore videos, IAppPaths paths, IVersionFolders folders, ILogger logger,
    IDiskSizes diskSizes) : IVersionTrimmer
{
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>The names inside a version folder a trim deletes.</summary>
    protected abstract IReadOnlyList<string> TrimmedParts { get; }

    /// <inheritdoc />
    public bool IsVideoOnly(string versionFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(versionFolder);
        return File.Exists(Path.Combine(versionFolder, VideoFolders.VideoOnlyFile));
    }

    /// <inheritdoc />
    public bool IsNewest(string versionFolder, IReadOnlyList<VideoRecord> records)
    {
        ArgumentException.ThrowIfNullOrEmpty(versionFolder);
        ArgumentNullException.ThrowIfNull(records);
        var full = Full(versionFolder);
        var number = folders.NumberOf(Path.GetFileName(full));
        var parent = Path.GetDirectoryName(full);

        // A folder that is not a "vN" version folder is treated as the newest: nothing is ever trimmed that this cannot place.
        if (number is null || parent is null)
        {
            return true;
        }

        // The versions of the same video that a record points at. A sibling folder no record names (a save that stopped, an old orphan)
        // is not a version a new one can start from, so it never makes the newest recorded version look older.
        var recorded = records.Select(r => Resolve(r.Folder)).OfType<string>()
            .Where(f => string.Equals(Path.GetDirectoryName(f), parent, PathComparison))
            .Select(f => folders.NumberOf(Path.GetFileName(f))).OfType<int>().ToList();

        // A folder no record points at is never trimmed either (the storage page lists only recorded versions).
        return !recorded.Contains(number.Value) || recorded.All(n => n <= number.Value);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Removable(string versionFolder, IReadOnlyList<VideoRecord> records)
    {
        ArgumentException.ThrowIfNullOrEmpty(versionFolder);
        ArgumentNullException.ThrowIfNull(records);
        if (!Directory.Exists(versionFolder) || IsNewest(versionFolder, records))
        {
            return [];
        }

        return TrimmedParts.Select(p => Path.Combine(versionFolder, p)).Where(p => Directory.Exists(p) || File.Exists(p)).ToList();
    }

    /// <inheritdoc />
    public string InputFileOf(string versionFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(versionFolder);
        var kept = Path.Combine(versionFolder, VideoFolders.Source, VideoFolders.InputFile);
        var trimmed = Path.Combine(versionFolder, VideoFolders.TrimmedInputFile);
        return !File.Exists(kept) && File.Exists(trimmed) ? trimmed : kept;
    }

    /// <inheritdoc />
    public async Task<long> TrimAsync(string versionFolder, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(versionFolder);

        // Checked again here against the records of now (the storage page's list may be older than a version made since).
        var records = await videos.AllAsync(cancellationToken).ConfigureAwait(false);
        if (!Directory.Exists(versionFolder) || IsNewest(versionFolder, records))
        {
            throw new InvalidOperationException("The newest version of a video keeps everything a new version needs; it cannot be trimmed.");
        }

        // The scene texts and timing the Produced videos page shows stay readable (0.1.76): the small render input is copied next to the video.
        var input = Path.Combine(versionFolder, VideoFolders.Source, VideoFolders.InputFile);
        if (File.Exists(input))
        {
            File.Copy(input, Path.Combine(versionFolder, VideoFolders.TrimmedInputFile), overwrite: true);
        }

        long freed = 0;
        foreach (var part in Removable(versionFolder, records))
        {
            var bytes = diskSizes.Of(part);
            await discard.DiscardAsync(part, cancellationToken).ConfigureAwait(false);
            freed += bytes;
        }

        // The marker last: a trim stopped by a locked file leaves a version that still says what it is (the rest is tried again).
        await File.WriteAllTextAsync(Path.Combine(versionFolder, VideoFolders.VideoOnlyFile),
            "Kept as video only (the project, the clips and the music copy were deleted); it cannot be made again or fixed.", cancellationToken)
            .ConfigureAwait(false);
        logger.LogInformation("Version {Version} kept as video only: {Bytes} bytes freed", Path.GetFileName(Path.TrimEndingDirectorySeparator(versionFolder)), freed);
        return freed;
    }

    private string? Resolve(string relative)
    {
        try
        {
            return Full(LibraryPaths.Resolve(paths.LibraryDirectory, relative));
        }
        catch (InvalidOperationException)
        {
            // A record that points outside the library names no version here.
            return null;
        }
    }

    private static string Full(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}
