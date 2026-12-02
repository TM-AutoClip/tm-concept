namespace TMConcept.Core.Media;

/// <summary>The read side of <see cref="MuxPhoto"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMuxPhoto
{
    /// <summary>The picture, a file name inside the mux folder (PNG, JPEG or WebP).</summary>
    string File { get; }

    /// <summary>Left edge in video pixels.</summary>
    int X { get; }

    /// <summary>Top edge in video pixels.</summary>
    int Y { get; }

    /// <summary>Width and height of the circle (even).</summary>
    int Size { get; }

    /// <summary>It fades in from here.</summary>
    double StartSeconds { get; }

    /// <summary>It stays until here.</summary>
    double EndSeconds { get; }

    /// <summary>Length of the fade-in.</summary>
    double FadeSeconds { get; }

    /// <summary>Frames per second of the video.</summary>
    int Fps { get; }
}
