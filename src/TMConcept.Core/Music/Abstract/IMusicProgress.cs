namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicProgress"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicProgress
{
    /// <summary>The running stage, from 1 (0 = none: <see cref="Unknown"/>).</summary>
    int Stage { get; }

    /// <summary>How many stages the run has (0 = none).</summary>
    int Stages { get; }

    /// <summary>How much of the stage is done.</summary>
    long Done { get; }

    /// <summary>The stage's length (0 = not known).</summary>
    long Total { get; }

    /// <summary>What the stage counts.</summary>
    MusicProgressUnit Unit { get; }

    /// <summary>The stage has a length (a percentage can be shown).</summary>
    bool Counted { get; }

    /// <summary>The run names its stages.</summary>
    bool Staged { get; }

    /// <summary>The running stage's percentage, 0–100 (0 without a length).</summary>
    int Percent { get; }

    /// <summary>The piece of a joined length this report is of (music 1, from 1; 0 = one piece).</summary>
    int Piece { get; }

    /// <summary>The planned pieces of a joined length (music 1).</summary>
    int Pieces { get; }
}
