using TMConcept.Core.Tools;

namespace TMConcept.Speech.Music;

/// <summary>
/// ACE-Step 1.5's weight files as a pinned file store (S8, 29 Nov 2026; <see cref="PinnedAssetStoreBase{TKey}"/>): the key is the weight list
/// of rakkase's pinned <c>scripts/modeller.json</c> (<see cref="RakkaseInstaller"/> reads and checks it), each file pinned by its SHA-256 and
/// size, only from Hugging Face. A file counts when it is there with its size; the progress line names the file.
/// </summary>
public sealed class RakkaseWeightStore(IArchiveDownloader downloader) : PinnedAssetStoreBase<IReadOnlyList<RakkaseWeight>>(downloader)
{
    /// <inheritdoc />
    protected override IReadOnlyList<PinnedDownload> Downloads(IReadOnlyList<RakkaseWeight> key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.Select(w => new PinnedDownload(new ToolArchive(ToolKind.MusicWeights, RakkasePins.WeightsRevision[..12], "any", w.Url, w.Sha256,
            string.Empty, w.Target, w.Bytes), w.File)).ToList();
    }

    /// <inheritdoc />
    protected override bool Present(PinnedDownload download) => HasPinnedSize(download);

    /// <inheritdoc />
    protected override string ProgressText(PinnedDownload download, ToolProgress progress)
    {
        ArgumentNullException.ThrowIfNull(download);
        return download.File.ExecutablePath;
    }
}
