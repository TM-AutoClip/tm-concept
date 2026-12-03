namespace TMConcept.Core.Music;

/// <summary>
/// The read side of <see cref="MusicGuide"/> (music 4, 3 Dec 2026): what the video's coding model is told of the generated piece's music model
/// and what it may ask of the piece.
/// </summary>
public interface IMusicGuide
{
    /// <summary>The model's usage guide (<see cref="IMusicModelGuide.Write"/>; lines end with a line break).</summary>
    string Text { get; }

    /// <summary>What to write for the piece, one line per field (<see cref="IMusicPieceFormat.Ask"/>); empty when it is asked nothing.</summary>
    string Ask { get; }

    /// <summary>The fields the coding model may fill (<see cref="IMusicPieceFormat.Writable"/>; none = it only reads the guide).</summary>
    MusicPromptField Fields { get; }
}
