using TMConcept.Core.DiskSpace;
using TMConcept.Core.Paths;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// The older versions of the made videos whose re-make material is still on disk (0.1.76, plan L4), one storage row each
/// (<see cref="VideoOnlyItem"/>): a version that is not the newest of its video among the video records
/// (<see cref="IVersionTrimmer.IsNewest"/>; 0.1.76: a newer folder no record names does not count), not kept as video only yet, with
/// something to delete. Nothing is listed while work runs (a new version may be in the making).
/// </summary>
public sealed class VideoOnlyDiskSource(AppPaths paths, IVideoStore videos, IVersionTrimmer trimmer, ICurrentProfile session, IAppText text,
    Core.DiskSpace.IDiskSizes diskSizes) : IDiskItemSource
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<IDiskItem>> ListAsync(UsageMap usage, CancellationToken cancellationToken)
    {
        if (session.WorkRunning)
        {
            return [];
        }

        var records = await videos.AllAsync(cancellationToken).ConfigureAwait(false);
        return await Task.Run<IReadOnlyList<IDiskItem>>(() => records.OrderBy(r => r.Title, StringComparer.CurrentCulture).ThenBy(r => r.Folder, StringComparer.Ordinal)
            .Select(r => Row(r, records)).OfType<IDiskItem>().ToList(), cancellationToken).ConfigureAwait(false);
    }

    private VideoOnlyItem? Row(VideoRecord record, IReadOnlyList<VideoRecord> records)
    {
        string folder;
        try
        {
            folder = LibraryPaths.Resolve(paths.LibraryDirectory, record.Folder);
        }
        catch (InvalidOperationException)
        {
            // A record that points outside the library is never offered.
            return null;
        }

        if (!Directory.Exists(folder) || trimmer.IsVideoOnly(folder))
        {
            return null;
        }

        var parts = trimmer.Removable(folder, records);
        var bytes = diskSizes.Of(parts);
        return parts.Count == 0 || bytes == 0
            ? null
            : new VideoOnlyItem(VideoOnlyItem.KeyPrefix + record.Id.ToString("N"),
                text.Format("storage.item.video_only", record.Title, Path.GetFileName(Path.TrimEndingDirectorySeparator(folder))), bytes, folder, parts, trimmer);
    }
}
