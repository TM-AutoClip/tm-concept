namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicEstimate"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicEstimate
{
    /// <summary>The length made (music 1: several pieces joined when the model's longest is shorter; one piece of a model that does not join).</summary>
    int Seconds { get; }

    /// <summary>What the piece costs (0 for a local model).</summary>
    decimal Usd { get; }

    /// <summary>Whether <paramref name="Usd"/> is exact (a price per piece) or worked out from the length (a price per minute).</summary>
    bool Exact { get; }

    /// <summary>How many pieces are made for it (music 1; 1 = one piece).</summary>
    int Pieces { get; }

    /// <summary>
    /// The made length is measured and may be joined from pieces (review of music 1; ffprobe and ffmpeg are needed): more than one piece, or one
    /// piece of a free model that joins pieces, which gets another piece when it made less than asked.
    /// </summary>
    bool Joins { get; }
}
