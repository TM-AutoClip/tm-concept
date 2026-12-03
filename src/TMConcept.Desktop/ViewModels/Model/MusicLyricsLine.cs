namespace TMConcept.Desktop.ViewModels;

/// <summary>A line of the coloured words under the words box (music 2).</summary>
/// <param name="Pieces">Its pieces in order.</param>
public sealed record MusicLyricsLine(IReadOnlyList<MusicLyricsPiece> Pieces) : IMusicLyricsLine;
