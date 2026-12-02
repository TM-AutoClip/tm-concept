namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ScoreTrack"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScoreTrack
{
    /// <summary>The track's name (written into the MIDI file).</summary>
    string Name { get; }

    /// <summary>The MIDI channel (0–15).</summary>
    int Channel { get; }

    /// <summary>The General MIDI instrument (0–127; not used on the drum channel).</summary>
    int Program { get; }

    /// <summary>The channel volume (0–127).</summary>
    int Volume { get; }

    /// <summary>The place between the speakers (0 = left, 64 = middle, 127 = right).</summary>
    int Pan { get; }

    /// <summary>The notes.</summary>
    IReadOnlyList<ScoreNote> Notes { get; }
}
