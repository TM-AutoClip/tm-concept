namespace TMConcept.Engines.Playback;

/// <summary>What a playback reads.</summary>
public interface IPlaybackSource
{
    /// <summary>The ffmpeg program.</summary>
    string Ffmpeg { get; }

    /// <summary>The video file.</summary>
    string File { get; }

    /// <summary>The picture width.</summary>
    int Width { get; }

    /// <summary>The picture height.</summary>
    int Height { get; }

    /// <summary>Frames per second.</summary>
    int Fps { get; }

    /// <summary>The length.</summary>
    long DurationMs { get; }
}
