namespace TMConcept.Core.Music;

/// <summary>
/// "Sesi temizle" (music 5, 3 Dec 2026): a piece of Müziklerim cleaned by the chosen cleaner into a new Müziklerim piece; the original stays as
/// it is, so both are listed and either can be played, used or deleted.
/// </summary>
public interface IMusicCleaning
{
    /// <summary>Every cleaner the app has (installed or not), in their DI order.</summary>
    IReadOnlyList<IMusicCleaner> Cleaners { get; }

    /// <summary>
    /// The work folders of the cleanings running now (review of music 5: the start-up sweep never deletes them; every other folder under
    /// <c>&lt;work&gt;/music-clean</c> is the leftover of a closed or killed app, or of a file the remover could not delete).
    /// </summary>
    IReadOnlyCollection<string> ActiveFolders { get; }

    /// <summary>
    /// Cleans <paramref name="piece"/> with <paramref name="cleaner"/> (installed) into a new piece named <paramref name="title"/>; its work
    /// folder is removed however it ends. A failure throws <see cref="MusicGenerationException"/>.
    /// </summary>
    Task<MyMusicEntry> CleanAsync(MyMusicEntry piece, IMusicCleaner cleaner, string title, CancellationToken cancellationToken);
}
