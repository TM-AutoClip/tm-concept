using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// "Müziklerim" in memory (music 3): the pieces a test puts in (<see cref="Entries"/>), the pieces added (made for a video or on the page),
/// found by id as they are now. Nothing is written to disk; an added piece keeps its file where it is (or fails as a full disk would).
/// </summary>
internal sealed class FakeMyMusic : IMyMusic
{
    /// <summary>The pieces, oldest first.</summary>
    public List<MyMusicEntry> Entries { get; } = [];

    /// <summary>Every add fails as a full disk would.</summary>
    public bool Fail { get; init; }

    /// <inheritdoc />
    public string Folder => string.Empty;

    /// <inheritdoc />
    public Task<IReadOnlyList<MyMusicEntry>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MyMusicEntry>>([.. Entries.AsEnumerable().Reverse()]);

    /// <inheritdoc />
    public Task<MyMusicEntry> AddFileAsync(string file, CancellationToken cancellationToken) =>
        Task.FromResult(Add(new MyMusicEntry { Track = new MusicTrack { Title = Path.GetFileNameWithoutExtension(file), File = file } }));

    /// <inheritdoc />
    public Task<MyMusicEntry> AddGeneratedAsync(GeneratedPiece piece, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(piece);
        return Fail
            ? throw new IOException("There is not enough space on the disk.")
            : Task.FromResult(Add(new MyMusicEntry
            {
                Generated = true,
                Model = piece.Model,
                Prompt = piece.Prompt,
                Usd = piece.Usd,
                VideoId = piece.VideoId,
                VideoTitle = piece.VideoTitle,
                Theme = piece.Theme,
                Track = new MusicTrack { Title = piece.Title, File = piece.File, Bpm = piece.Bpm },
            }));
    }

    /// <inheritdoc />
    public Task<MyMusicEntry> AddCleanedAsync(CleanedPiece piece, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Not used by these tests.");

    /// <inheritdoc />
    public Task RemoveAsync(string id, CancellationToken cancellationToken)
    {
        Entries.RemoveAll(e => e.Track.Id == id);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<MyMusicEntry?> FindAsync(string id, CancellationToken cancellationToken) =>
        Task.FromResult(Entries.FirstOrDefault(e => e.Track.Id == id && File.Exists(e.Track.File)));

    /// <inheritdoc />
    public Task<MyMusicEntry?> RenameAsync(string id, string title, CancellationToken cancellationToken)
    {
        var entry = Entries.FirstOrDefault(e => e.Track.Id == id);
        entry?.Track.Title = title.Trim();
        return Task.FromResult(entry);
    }

    /// <inheritdoc />
    public Task<MyMusicEntry?> ReplaceFileAsync(string id, string file, CancellationToken cancellationToken)
    {
        var entry = Entries.FirstOrDefault(e => e.Track.Id == id);
        entry?.Track.File = file;
        return Task.FromResult(entry);
    }

    private MyMusicEntry Add(MyMusicEntry entry)
    {
        entry.Track.Id = MusicLibraryRules.MinePrefix + Guid.NewGuid().ToString("N");
        Entries.Add(entry);
        return entry;
    }
}
