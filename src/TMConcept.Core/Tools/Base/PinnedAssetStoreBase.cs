namespace TMConcept.Core.Tools;

/// <summary>
/// The steps every pinned file store shares (S8, 29 Nov 2026; before, each of the whisper.cpp model, the local image models, the Python voices,
/// the SoundFont, the local music models and ACE-Step's weights wrote them again): which files of a key are missing, whether all are there,
/// and the download of the missing ones one by one, the progress weighted by their sizes. A store says where its files go
/// (<see cref="Downloads"/>), when a file counts as there (<see cref="Present"/>: by default it exists; the downloader only names a file after
/// its SHA-256 matched), what a progress line says and what it logs per file. What comes after the files (a marker, a licence notice, a
/// summary line) stays in the store. A new store of pinned files (the sound effect pack) derives from here.
/// </summary>
/// <typeparam name="TKey">What the store keeps files of.</typeparam>
public abstract class PinnedAssetStoreBase<TKey>(IArchiveDownloader downloader) : IPinnedAssetStore<TKey>
{
    /// <summary>The downloader (a store that also downloads other things, such as a source archive, uses the same one).</summary>
    protected IArchiveDownloader Downloader { get; } = downloader;

    /// <inheritdoc />
    public IReadOnlyList<ToolArchive> Missing(TKey key) => MissingDownloads(key).Select(d => d.File).ToList();

    /// <inheritdoc />
    public bool Installed(TKey key) => MissingDownloads(key).Count == 0;

    /// <inheritdoc />
    public async Task<int> DownloadMissingAsync(TKey key, IProgress<ToolProgress>? progress, CancellationToken cancellationToken)
    {
        var missing = MissingDownloads(key);
        var total = Math.Max(1, missing.Sum(d => d.File.ApproximateBytes));
        long done = 0;
        foreach (var download in missing)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(download.Target)!);
            var before = done;
            var bytes = download.File.ApproximateBytes;
            var part = new Progress<ToolProgress>(p => progress?.Report(new ToolProgress((before + (p.Share * bytes)) / total, ProgressText(download, p))));
            await Downloader.DownloadAsync(download.File, download.Target, part, cancellationToken).ConfigureAwait(false);
            done += bytes;
            Downloaded(key, download);
        }

        return missing.Count;
    }

    /// <summary>Whether <paramref name="download"/> is there with its pinned size (for stores whose files are checked by size as well).</summary>
    protected static bool HasPinnedSize(PinnedDownload download)
    {
        ArgumentNullException.ThrowIfNull(download);
        var file = new FileInfo(download.Target);
        return file.Exists && file.Length == download.File.ApproximateBytes;
    }

    /// <summary>Every file of <paramref name="key"/> with where it goes.</summary>
    protected abstract IReadOnlyList<PinnedDownload> Downloads(TKey key);

    /// <summary>Whether <paramref name="download"/> counts as there (by default: the file exists).</summary>
    protected virtual bool Present(PinnedDownload download)
    {
        ArgumentNullException.ThrowIfNull(download);
        return File.Exists(download.Target);
    }

    /// <summary>The text of a progress line while <paramref name="download"/> comes (by default the downloader's own).</summary>
    protected virtual string ProgressText(PinnedDownload download, ToolProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        return progress.Text;
    }

    /// <summary>Called after each downloaded file (a store's log line); by default nothing.</summary>
    protected virtual void Downloaded(TKey key, PinnedDownload download)
    {
    }

    private List<PinnedDownload> MissingDownloads(TKey key) => Downloads(key).Where(d => !Present(d)).ToList();
}
