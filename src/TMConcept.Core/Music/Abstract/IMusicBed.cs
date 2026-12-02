namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicBed"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicBed
{
    /// <summary>Where the track starts.</summary>
    double EntrySeconds { get; }

    /// <summary>Where each copy ends.</summary>
    double LoopEndSeconds { get; }

    /// <summary>How many copies (1 = no loop).</summary>
    int Copies { get; }

    /// <summary>The cross-fade between two copies (0 without a loop).</summary>
    double CrossfadeSeconds { get; }

    /// <summary>The length that is needed.</summary>
    double LengthSeconds { get; }

    /// <summary>The length the copies give: every copy less the cross-fades between them.</summary>
    double TotalSeconds { get; }
}
