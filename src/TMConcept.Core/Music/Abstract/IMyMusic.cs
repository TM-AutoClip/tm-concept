namespace TMConcept.Core.Music;

/// <summary>
/// The user's own music collection (0.1.54, "Müziklerim"): pieces made on the "Müzik üret" page, pieces made for a video (music 3) and audio
/// files the user added. Each file is a copy in <c>&lt;data&gt;/my-music</c> (the original may move); the list is a JSON file next to them. A
/// video's music choice can take any of them (<see cref="Styles.MusicSource.MyMusic"/>). Nothing here uses the network.
/// </summary>
public interface IMyMusic
{
    /// <summary>The collection's folder.</summary>
    string Folder { get; }

    /// <summary>Every piece, newest first.</summary>
    Task<IReadOnlyList<MyMusicEntry>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Copies the user's audio file into the collection.</summary>
    Task<MyMusicEntry> AddFileAsync(string file, CancellationToken cancellationToken);

    /// <summary>Moves a made piece into the collection with its model, prompt, reference and cost.</summary>
    Task<MyMusicEntry> AddGeneratedAsync(GeneratedPiece piece, CancellationToken cancellationToken);

    /// <summary>
    /// Moves a cleaned copy into the collection as a new piece (music 5, "Sesi temizle"): it takes its original's model, prompt, reference,
    /// licence and tempo, names its original and its cleaner, costs nothing; the original stays as it is.
    /// </summary>
    Task<MyMusicEntry> AddCleanedAsync(CleanedPiece piece, CancellationToken cancellationToken);

    /// <summary>Removes a piece from the list and deletes its file for good (the caller asked first).</summary>
    Task RemoveAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// The piece <paramref name="id"/> as it is now (music 3: its name may have changed, its file been replaced); null when it is no longer in
    /// the collection or its file is gone.
    /// </summary>
    Task<MyMusicEntry?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the piece <paramref name="id"/> a new name (music 3; trimmed, at most <see cref="MusicLibraryRules.MineTitleMax"/> characters; an
    /// empty name is refused with <see cref="ArgumentException"/>). Returns the piece; null when it is no longer in the collection.
    /// </summary>
    Task<MyMusicEntry?> RenameAsync(string id, string title, CancellationToken cancellationToken);

    /// <summary>
    /// Puts <paramref name="file"/> in place of the piece's file (music 3: a piece edited outside the app comes back under the same entry, so
    /// every profile and video that chose it gets the edited sound): the file is copied in, the old copy is deleted for good (the caller asked
    /// first), the name, origin and link stay; its length is read again. The piece's own file chosen again (edited where it lies) is only read
    /// again. Returns the piece; null when it is no longer in the collection.
    /// </summary>
    Task<MyMusicEntry?> ReplaceFileAsync(string id, string file, CancellationToken cancellationToken);
}
