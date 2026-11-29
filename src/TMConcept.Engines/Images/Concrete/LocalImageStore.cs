using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;
using TMConcept.Core.Tools;

namespace TMConcept.Engines.Images;

/// <summary>
/// The weight files of the local image models in <c>&lt;tools&gt;/images/&lt;model&gt;/</c>. A file is there only after its SHA-256 matched (the
/// downloader writes a <c>.part</c> file and moves it into place after the check). The missing files and their download come from
/// <see cref="PinnedAssetStoreBase{TKey}"/> (S8).
/// </summary>
public sealed class LocalImageStore(IAppPaths paths, IArchiveDownloader downloader, ILogger<LocalImageStore> logger)
    : PinnedAssetStoreBase<LocalImageModel>(downloader)
{
    /// <summary>The model's folder.</summary>
    public string Folder(LocalImageModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Path.Combine(paths.ToolsDirectory, "images", model.Id);
    }

    /// <summary>The path of one weights file.</summary>
    public string File(LocalImageModel model, ToolArchive file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return Path.Combine(Folder(model), file.ExecutablePath);
    }

    /// <summary>Downloads the missing files (network; only after the user agreed).</summary>
    public async Task InstallAsync(LocalImageModel model, IProgress<ToolProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        Directory.CreateDirectory(Folder(model));
        await DownloadMissingAsync(model, progress, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override IReadOnlyList<PinnedDownload> Downloads(LocalImageModel key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.Files.Select(f => new PinnedDownload(f, File(key, f))).ToList();
    }

    /// <inheritdoc />
    protected override void Downloaded(LocalImageModel key, PinnedDownload download)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(download);
        logger.LogInformation("Image model {Model}: {File} downloaded and verified", key.Id, download.File.ExecutablePath);
    }
}
