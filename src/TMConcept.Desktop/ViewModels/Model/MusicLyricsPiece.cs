namespace TMConcept.Desktop.ViewModels;

/// <summary>A piece of a line of the coloured words under the words box (music 2).</summary>
/// <param name="Text">The text as written.</param>
/// <param name="Tag">A tag the chosen model knows (coloured).</param>
/// <param name="Unknown">A tag the chosen model does not know (red).</param>
public sealed record MusicLyricsPiece(string Text, bool Tag, bool Unknown) : IMusicLyricsPiece;
