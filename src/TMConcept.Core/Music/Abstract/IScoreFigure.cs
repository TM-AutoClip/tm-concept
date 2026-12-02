namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ScoreFigure"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScoreFigure
{
    /// <summary>Each bar's note lengths in eighth notes (<see cref="ScoreRhythms.Cells"/>).</summary>
    IReadOnlyList<IReadOnlyList<int>> Rhythms { get; }

    /// <summary>Each bar's moves between notes, in scale steps.</summary>
    IReadOnlyList<IReadOnlyList<int>> Steps { get; }

    /// <summary>Which notes of a bar (by position) rest instead of sounding (never the first).</summary>
    IReadOnlyList<bool> Rests { get; }
}
