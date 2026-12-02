namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ScoreNote"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScoreNote
{
    /// <summary>The tick it starts on (0 = the first beat).</summary>
    int Start { get; }

    /// <summary>How many ticks it lasts (at least one).</summary>
    int Length { get; }

    /// <summary>The MIDI note number (60 = middle C; on the drum channel the drum sound).</summary>
    int Pitch { get; }

    /// <summary>How hard it is struck (1–127).</summary>
    int Velocity { get; }
}
