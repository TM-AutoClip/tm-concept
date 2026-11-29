namespace TMConcept.Core.Tools;

/// <summary>
/// A store of pinned files (S8 of the code layout report, 29 Nov 2026): the files an asset needs (a model's weights, a voice's files, a
/// SoundFont), each pinned by its address, SHA-256 and size, put where the store keeps them. Files only: nothing is started. The download is
/// called only after the user agreed (rule 18).
/// </summary>
/// <typeparam name="TKey">What the store keeps files of (an image model, a voice, a music model; the pinned file itself for a store of one).</typeparam>
public interface IPinnedAssetStore<in TKey>
{
    /// <summary>The files of <paramref name="key"/> that are not there yet.</summary>
    IReadOnlyList<ToolArchive> Missing(TKey key);

    /// <summary>Whether every file of <paramref name="key"/> is there.</summary>
    bool Installed(TKey key);

    /// <summary>
    /// Downloads every missing file of <paramref name="key"/> (network); <paramref name="progress"/> gets the share of the bytes. Returns how
    /// many were downloaded. The downloader checks each SHA-256 and names a file only after the check.
    /// </summary>
    Task<int> DownloadMissingAsync(TKey key, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
