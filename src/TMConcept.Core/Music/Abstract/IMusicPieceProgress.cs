namespace TMConcept.Core.Music;

/// <summary>
/// The progress of one piece of a joined length (music 1): what the piece's run reports, passed on with the piece's number and the planned
/// count (<see cref="MusicProgress.Piece"/>, <see cref="MusicProgress.Pieces"/>), so the bar says "Parça 2/4".
/// </summary>
public interface IMusicPieceProgress : IProgress<MusicProgress>
{
    /// <summary>The piece's number, from 1.</summary>
    int Piece { get; }

    /// <summary>The planned count.</summary>
    int Pieces { get; }
}
