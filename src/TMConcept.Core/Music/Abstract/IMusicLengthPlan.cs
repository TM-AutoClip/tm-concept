namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicLengthPlan"/> (music 1).</summary>
public interface IMusicLengthPlan
{
    /// <summary>The length the result has (seconds): the asked one, or the one piece's when the pieces are not joined.</summary>
    int Seconds { get; }

    /// <summary>The seconds asked of each piece, in order (one entry: a single piece).</summary>
    IReadOnlyList<int> Pieces { get; }

    /// <summary>The cross-fade between two pieces (seconds).</summary>
    double CrossfadeSeconds { get; }

    /// <summary>The pieces are joined (more than one) or a single piece is measured and may get more (a model that joins pieces).</summary>
    bool Joins { get; }
}
