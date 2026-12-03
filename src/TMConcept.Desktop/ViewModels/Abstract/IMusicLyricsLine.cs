namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MusicLyricsLine"/> (music 2).</summary>
public interface IMusicLyricsLine
{
    /// <summary>See <see cref="MusicLyricsLine.Pieces"/>.</summary>
    IReadOnlyList<MusicLyricsPiece> Pieces { get; }
}
