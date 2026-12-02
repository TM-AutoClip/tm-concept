namespace TMConcept.Core.Media;

/// <summary>The read side of <see cref="MuxMusic"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMuxMusic
{
    /// <summary>The music file (a full path; it is in the run's work folder).</summary>
    string File { get; }

    /// <summary>The track is shorter than the video: it is played again from its start until the video ends.</summary>
    bool Loop { get; }

    /// <summary>The video's length: the music is cut there.</summary>
    double DurationSeconds { get; }

    /// <summary>The level as an ffmpeg <c>volume</c> expression of <c>t</c> (<see cref="MusicEnvelope.Expression"/>).</summary>
    string Volume { get; }

    /// <summary>The fade-out at the end (0 = none).</summary>
    double FadeOutSeconds { get; }

    /// <summary>Where the music starts in the video (0.1.45, the scene plan's hint; 0 = with the video).</summary>
    double StartSeconds { get; }

    /// <summary>Where the music ends in the video (0.1.45; null = with the video). The fade-out ends there.</summary>
    double? EndSeconds { get; }

    /// <summary>The fade-in at the music's start (0.1.45; 0 = none).</summary>
    double FadeInSeconds { get; }
}
