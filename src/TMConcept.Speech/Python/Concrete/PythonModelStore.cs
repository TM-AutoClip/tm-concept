using Microsoft.Extensions.Logging;
using TMConcept.Core.Tools;

namespace TMConcept.Speech.Python;

/// <summary>
/// The model files of the Python voices: downloaded one by one into <c>&lt;tools&gt;/speech-py/models/&lt;code&gt;</c> (a file is there only after
/// its SHA-256 matched; a broken download is deleted), only when the user confirmed the download. The worker reads them from there, offline.
/// The missing files, "installed" and the download come from <see cref="PinnedAssetStoreBase{TKey}"/> (S8).
/// </summary>
public sealed class PythonModelStore(IPythonLayout layout, IArchiveDownloader downloader, ILogger<PythonModelStore> logger)
    : PinnedAssetStoreBase<PythonVoice>(downloader)
{
    /// <summary>The model folder of a voice.</summary>
    public string Folder(PythonVoice voice)
    {
        ArgumentNullException.ThrowIfNull(voice);
        return layout.ModelFolder(voice.Code);
    }

    /// <summary>Downloads the missing files of a voice (only after the user agreed).</summary>
    public Task InstallAsync(PythonVoice voice, IProgress<ToolProgress>? progress, CancellationToken cancellationToken) =>
        DownloadMissingAsync(voice, progress, cancellationToken);

    /// <inheritdoc />
    protected override IReadOnlyList<PinnedDownload> Downloads(PythonVoice key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.Files.Select(f => new PinnedDownload(f, Path.Combine(Folder(key), f.ExecutablePath))).ToList();
    }

    /// <inheritdoc />
    protected override void Downloaded(PythonVoice key, PinnedDownload download)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(download);
        logger.LogInformation("{Voice}: {File} downloaded and verified", key.Name, download.File.ExecutablePath);
    }
}
