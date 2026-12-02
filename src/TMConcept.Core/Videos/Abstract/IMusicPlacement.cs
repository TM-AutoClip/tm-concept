namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="MusicPlacement"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicPlacement
{
    /// <summary>The laid-out track in the work folder; null = the track itself.</summary>
    string? BedFile { get; }

    /// <summary>The laid-out track's length (0 without one).</summary>
    double BedSeconds { get; }

    /// <summary>Where the music starts in the video.</summary>
    double StartSeconds { get; }

    /// <summary>Where it ends; null = with the video.</summary>
    double? EndSeconds { get; }

    /// <summary>Its fade-in.</summary>
    double FadeInSeconds { get; }

    /// <summary>Its fade-out before <paramref name="EndSeconds"/> (unused when it ends with the video: the template's fade-out).</summary>
    double EndFadeSeconds { get; }
}
