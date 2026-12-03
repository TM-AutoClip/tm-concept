namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicPieceProgress" />
/// <param name="target">Where the reports go (the music page's bar, the video's step row).</param>
/// <param name="piece">The piece's number, from 1.</param>
/// <param name="pieces">The planned count.</param>
public sealed class MusicPieceProgress(IProgress<MusicProgress> target, int piece, int pieces) : IMusicPieceProgress
{
    /// <inheritdoc />
    public int Piece { get; } = piece;

    /// <inheritdoc />
    public int Pieces { get; } = pieces;

    /// <inheritdoc />
    public void Report(MusicProgress value)
    {
        ArgumentNullException.ThrowIfNull(value);
        target.Report(value with { Piece = Piece, Pieces = Pieces });
    }
}
