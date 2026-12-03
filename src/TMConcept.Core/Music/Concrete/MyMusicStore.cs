using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Media;
using TMConcept.Core.Paths;
using TMConcept.Core.Render;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// <see cref="IMyMusic"/> in <c>&lt;data&gt;/my-music</c> (0.1.54): every piece as <c>&lt;guid&gt;.&lt;ext&gt;</c>, the list in
/// <see cref="MusicLibraryRules.MineIndex"/> (written to a temporary file first, then moved over the old one). One change at a time. A piece
/// whose file is gone is left out of the list. Its length is read with ffprobe when ffmpeg is installed (0 otherwise; the video reads it
/// anyway). An added file's licence is the user's (<see cref="AssetLicenses.OwnFile"/>); a made piece's is its model's
/// (<see cref="AssetLicenses.GeneratedPrefix"/>), so a video plays both from their start.
/// </summary>
public sealed class MyMusicStore(IAppPaths paths, IMediaTools media, IFolderDiscard discard, ILogger<MyMusicStore> logger, IFileCopier files) : IMyMusic, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <inheritdoc />
    public string Folder => Path.Combine(paths.DataDirectory, MusicLibraryRules.MineFolder);

    private string Index => Path.Combine(Folder, MusicLibraryRules.MineIndex);

    /// <inheritdoc />
    public async Task<IReadOnlyList<MyMusicEntry>> ListAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return (await ReadAsync(cancellationToken).ConfigureAwait(false)).Where(e => File.Exists(e.Track.File))
                .OrderByDescending(e => e.AddedAtUtc).ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<MyMusicEntry> AddFileAsync(string file, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(file);
        if (!File.Exists(file))
        {
            throw new FileNotFoundException("The music file was not found.", Path.GetFileName(file));
        }

        var entry = new MyMusicEntry
        {
            Track = new MusicTrack
            {
                Title = Path.GetFileNameWithoutExtension(file),
                License = AssetLicenses.OwnFile,
            },
        };
        await StoreAsync(entry, file, move: false, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("My music: {Name} added from a file", entry.Track.Title);
        return entry;
    }

    /// <inheritdoc />
    public async Task<MyMusicEntry> AddGeneratedAsync(GeneratedPiece piece, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(piece);
        ArgumentException.ThrowIfNullOrEmpty(piece.File);
        var entry = new MyMusicEntry
        {
            Generated = true,
            Model = piece.Model,
            Prompt = piece.Prompt,
            ReferenceName = piece.ReferenceName,
            Usd = piece.Usd,
            VideoId = piece.VideoId,
            VideoTitle = piece.VideoTitle,
            Theme = piece.Theme,
            Track = new MusicTrack
            {
                Title = TitleOf(piece.Title.Trim().Length > 0 ? piece.Title : Path.GetFileNameWithoutExtension(piece.File)),
                Artist = piece.Model,
                License = AssetLicenses.GeneratedPrefix + piece.Model,
                Bpm = Math.Max(0, piece.Bpm),
            },
        };
        await StoreAsync(entry, piece.File, move: true, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("My music: a piece made by {Model} added ({Usd} USD{Video})", piece.Model, piece.Usd,
            piece.VideoId is { } video ? ", for the video " + video.ToString("N") : string.Empty);
        return entry;
    }

    /// <inheritdoc />
    public async Task<MyMusicEntry> AddCleanedAsync(CleanedPiece piece, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(piece);
        ArgumentException.ThrowIfNullOrEmpty(piece.File);
        var source = piece.Source;
        var entry = new MyMusicEntry
        {
            Generated = source.Generated,
            Model = source.Model,
            Prompt = source.Prompt,
            ReferenceName = source.ReferenceName,
            CleanedFrom = source.Track.Id,
            Cleaner = piece.Cleaner,
            Track = new MusicTrack
            {
                Title = piece.Title.Trim().Length > 0 ? piece.Title.Trim() : source.Track.Title,
                Artist = source.Track.Artist,
                License = source.Track.License,
                Attribution = source.Track.Attribution,
                Bpm = source.Track.Bpm,
            },
        };
        await StoreAsync(entry, piece.File, move: true, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("My music: a copy of {Name} cleaned by {Cleaner} added; the original stays", source.Track.Title, piece.Cleaner);
        return entry;
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string id, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var all = await ReadAsync(cancellationToken).ConfigureAwait(false);
            var entry = all.FirstOrDefault(e => e.Track.Id == id);
            if (entry is null)
            {
                return;
            }

            if (File.Exists(entry.Track.File) && LibraryPaths.Inside(entry.Track.File, Folder))
            {
                await discard.DiscardAsync(entry.Track.File, cancellationToken).ConfigureAwait(false);
            }

            all.Remove(entry);
            await WriteAsync(all, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("My music: {Name} removed", entry.Track.Title);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<MyMusicEntry?> FindAsync(string id, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return (await ReadAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(e => e.Track.Id == id && File.Exists(e.Track.File));
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<MyMusicEntry?> RenameAsync(string id, string title, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(title);
        if (title.Trim().Length == 0)
        {
            throw new ArgumentException("A piece needs a name.", nameof(title));
        }

        return await ChangeAsync(id, entry =>
        {
            var old = entry.Track.Title;
            entry.Track.Title = TitleOf(title);
            logger.LogInformation("My music: {Old} renamed to {New}", old, entry.Track.Title);
            return Task.CompletedTask;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<MyMusicEntry?> ReplaceFileAsync(string id, string file, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(file);
        if (!File.Exists(file))
        {
            throw new FileNotFoundException("The music file was not found.", Path.GetFileName(file));
        }

        return await ChangeAsync(id, async entry =>
        {
            var old = entry.Track.File;
            if (!string.Equals(Path.GetFullPath(old), Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase))
            {
                // The new copy is written next to the old one first, so a failed copy leaves the piece as it was; then the old copy goes for
                // good (the user confirmed the replacement) and the new one takes the piece's name (same id, the extension of the new file).
                var name = entry.Track.Id.StartsWith(MusicLibraryRules.MinePrefix, StringComparison.Ordinal)
                    ? entry.Track.Id[MusicLibraryRules.MinePrefix.Length..]
                    : Guid.NewGuid().ToString("N");
                var target = Path.Combine(Folder, name + Path.GetExtension(file).ToLowerInvariant());
                var incoming = Path.Combine(Folder, name + ".incoming" + Path.GetExtension(file).ToLowerInvariant());
                await files.CopyAsync(file, incoming, FileMode.Create, cancellationToken).ConfigureAwait(false);
                if (File.Exists(old) && LibraryPaths.Inside(old, Folder))
                {
                    await discard.DiscardAsync(old, cancellationToken).ConfigureAwait(false);
                }

                File.Move(incoming, target, overwrite: true);
                entry.Track.File = target;
            }

            entry.Track.Bytes = new FileInfo(entry.Track.File).Length;
            entry.Track.DurationSeconds = await SecondsAsync(entry.Track.File, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("My music: the file of {Name} was replaced", entry.Track.Title);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    // A name as it is kept: trimmed, at most as long as the page's box.
    private static string TitleOf(string title)
    {
        var trimmed = title.Trim();
        return trimmed.Length > MusicLibraryRules.MineTitleMax ? trimmed[..MusicLibraryRules.MineTitleMax].TrimEnd() : trimmed;
    }

    // One change of a piece under the collection's lock, written back at once; null when the piece is no longer listed.
    private async Task<MyMusicEntry?> ChangeAsync(string id, Func<MyMusicEntry, Task> change, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var all = await ReadAsync(cancellationToken).ConfigureAwait(false);
            if (all.FirstOrDefault(e => e.Track.Id == id) is not { } entry)
            {
                return null;
            }

            await change(entry).ConfigureAwait(false);
            await WriteAsync(all, cancellationToken).ConfigureAwait(false);
            return entry;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task StoreAsync(MyMusicEntry entry, string file, bool move, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(Folder);
        var target = Path.Combine(Folder, id + Path.GetExtension(file).ToLowerInvariant());
        if (move)
        {
            File.Move(file, target);
        }
        else
        {
            await files.CopyAsync(file, target, FileMode.CreateNew, cancellationToken).ConfigureAwait(false);
        }

        entry.Track.Id = MusicLibraryRules.MinePrefix + id;
        entry.Track.File = target;
        entry.Track.Bytes = new FileInfo(target).Length;
        entry.Track.DurationSeconds = await SecondsAsync(target, cancellationToken).ConfigureAwait(false);
        entry.AddedAtUtc = DateTimeOffset.UtcNow;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var all = await ReadAsync(cancellationToken).ConfigureAwait(false);
            all.Add(entry);
            await WriteAsync(all, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<int> SecondsAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            return await media.AudioDurationAsync(file, cancellationToken).ConfigureAwait(false) is { } ms ? (int)Math.Round(ms / 1000.0) : 0;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // ffmpeg is not installed yet: the length is read when a video uses the piece.
            logger.LogInformation("My music: the length of a piece could not be read now ({Error})", ex.Message);
            return 0;
        }
    }

    private async Task<List<MyMusicEntry>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(Index))
        {
            return [];
        }

        try
        {
            var text = await File.ReadAllTextAsync(Index, cancellationToken).ConfigureAwait(false);
            return JsonSerializer.Deserialize(text, CoreJsonContext.Default.ListMyMusicEntry) ?? [];
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "My music: the list could not be read; it starts empty (the files stay)");
            return [];
        }
    }

    private async Task WriteAsync(List<MyMusicEntry> all, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Folder);
        var temporary = Index + ".tmp";
        await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(all, CoreJsonContext.Default.ListMyMusicEntry), cancellationToken).ConfigureAwait(false);
        File.Move(temporary, Index, overwrite: true);
    }
}
