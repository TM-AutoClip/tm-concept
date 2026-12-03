namespace TMConcept.Core.Music;

/// <summary>
/// Keeps every piece a video made in "Müziklerim" (music 3, 3 Dec 2026; TODO "video sayfası müziği" (5): "video için üretilen müzikler
/// kaydedilir"): named "&lt;the video's short title&gt; — &lt;the piece's theme&gt;", linked to its video, so it can be renamed, chosen for
/// another video, edited outside the app and put back (<see cref="IMyMusic"/>). The video keeps its own copy in its version folder.
/// </summary>
public interface IVideoMusicKeeper
{
    /// <summary>
    /// Moves <paramref name="piece"/>'s file into the collection with its name made from its video title and theme (a name of its own is
    /// kept); a failure is logged on screen and returns null — the video goes on, it has its own copy.
    /// </summary>
    Task<MyMusicEntry?> KeepAsync(GeneratedPiece piece, CancellationToken cancellationToken);

    /// <summary>The name of a video's piece: the video's title and the theme, each cut at a word (either alone when the other is empty).</summary>
    string TitleOf(string videoTitle, string theme);
}
