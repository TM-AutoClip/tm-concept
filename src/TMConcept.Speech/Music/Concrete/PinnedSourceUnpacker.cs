using System.IO.Compression;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Tools;

namespace TMConcept.Speech.Music;

/// <summary>
/// The source archives of the local music models' installs (28 Nov 2026: ACE-Step 1.5 through rakkase, <see cref="RakkaseInstaller"/>, and
/// the other families, <see cref="LocalMusicStore"/>; called only after the user agreed to the download list, rule 18): pinned by SHA-256,
/// unpacked, their check file looked for, then put in place by the caller. The pinned weight files are downloaded by the stores themselves
/// (<see cref="PinnedAssetStoreBase{TKey}"/>, S8; <c>PinnedFileInstaller</c> did both before).
/// </summary>
public sealed class PinnedSourceUnpacker(IArchiveDownloader downloader, ILogger logger) : IPinnedSourceUnpacker
{
    /// <summary>
    /// Downloads the source archive <paramref name="archive"/> into <paramref name="downloads"/> (network), unpacks it there, checks that its
    /// root folder holds its check file (<see cref="ToolArchive.ExecutablePath"/>; otherwise <see cref="ToolInstallException"/> "archive"), hands
    /// that root folder to <paramref name="place"/> (which copies or moves it to <paramref name="target"/>) and removes what it unpacked.
    /// </summary>
    public async Task UnpackAsync(ToolArchive archive, string downloads, string target, Action<string, string> place, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(archive);
        ArgumentException.ThrowIfNullOrEmpty(downloads);
        ArgumentException.ThrowIfNullOrEmpty(target);
        ArgumentNullException.ThrowIfNull(place);
        Directory.CreateDirectory(downloads);
        var zip = Path.Combine(downloads, Path.GetFileName(archive.Root) + ".zip");
        await downloader.DownloadAsync(archive, zip, null, cancellationToken).ConfigureAwait(false);
        var staging = Path.Combine(downloads, "unpacked-" + Path.GetFileName(target));
        TryDelete(staging);
        await Task.Run(() =>
        {
            ZipFile.ExtractToDirectory(zip, staging, overwriteFiles: true);
            var top = Path.Combine(staging, archive.Root);
            if (!File.Exists(Path.Combine(top, archive.ExecutablePath)))
            {
                throw new ToolInstallException($"The archive of {archive.Root} has no {archive.ExecutablePath}.") { Code = "archive" };
            }

            place(top, target);
        }, cancellationToken).ConfigureAwait(false);
        TryDelete(staging);
    }

    /// <summary>Removes a temporary folder of an install; a folder that cannot be removed is only logged.</summary>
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
            logger.LogWarning(ex, "A temporary folder of a local music model's install could not be removed");
        }
    }
}
