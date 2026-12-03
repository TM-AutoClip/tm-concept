namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MusicLyricsPiece"/> (music 2).</summary>
public interface IMusicLyricsPiece
{
    /// <summary>See <see cref="MusicLyricsPiece.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="MusicLyricsPiece.Tag"/>.</summary>
    bool Tag { get; }

    /// <summary>See <see cref="MusicLyricsPiece.Unknown"/>.</summary>
    bool Unknown { get; }
}
