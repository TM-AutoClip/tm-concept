using Microsoft.Extensions.Logging;
using TMConcept.Core.Music;
using TMConcept.Core.Paths;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Music;

/// <inheritdoc cref="IMyMusicEditor" />
/// <remarks>
/// The collection does the work off the window's thread (<see cref="IMyMusic"/>); a video's file is found through its record (its folder under
/// the library, as the video list finds it).
/// </remarks>
public sealed class MyMusicEditor(IMyMusic collection, IVideoStore videos, IAppPaths paths, IFilePicker files, IConfirmDialog confirm,
    Os.IShellLauncher shell, IAppText text, ILogger<MyMusicEditor> logger) : IMyMusicEditor
{
    /// <inheritdoc />
    public async Task<string> RenameAsync(IMyMusicEntry entry, string title, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(title);
        try
        {
            var renamed = await Task.Run(() => collection.RenameAsync(entry.Track.Id, title, cancellationToken), cancellationToken).ConfigureAwait(true);
            return renamed is null ? text.Format("music.rename_failed", entry.Track.Title) : text.Format("music.renamed", renamed.Track.Title);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogWarning(ex, "A piece of My music could not be renamed");
            return text.Format("music.rename_failed", ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<string> OpenVideoAsync(IMyMusicEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.VideoId is { } id
            && await videos.GetAsync(id, cancellationToken).ConfigureAwait(true) is { } video
            && Path.Combine(LibraryPaths.Resolve(paths.LibraryDirectory, video.Folder), video.FileName) is var file
            && File.Exists(file))
        {
            shell.OpenPath(file);
            return string.Empty;
        }

        logger.LogInformation("The video of the piece {Title} is not there", entry.Track.Title);
        return text.Format("music.video_missing", entry.Track.Title);
    }

    /// <inheritdoc />
    public void Reveal(IMyMusicEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (File.Exists(entry.Track.File))
        {
            shell.Reveal(entry.Track.File);
        }
    }

    /// <inheritdoc />
    public async Task<string?> ReplaceAsync(IMyMusicEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (await files.PickMusicFileAsync().ConfigureAwait(true) is not { Length: > 0 } file)
        {
            return null;
        }

        var answer = await confirm.AskAsync(text["music.replace.title"], text.Format("music.replace.message", entry.Track.Title), text["music.replace.confirm"],
            danger: true).ConfigureAwait(true);
        if (!answer.Confirmed)
        {
            return null;
        }

        try
        {
            var replaced = await Task.Run(() => collection.ReplaceFileAsync(entry.Track.Id, file, cancellationToken), cancellationToken).ConfigureAwait(true);
            return replaced is null ? text.Format("music.replace_failed", entry.Track.Title) : text.Format("music.replaced", replaced.Track.Title);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(Core.Activity.LogEvents.OnScreen, ex, "The file of a piece of My music could not be replaced");
            return text.Format("music.replace_failed", ex.Message);
        }
    }
}
