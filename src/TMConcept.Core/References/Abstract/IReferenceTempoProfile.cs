namespace TMConcept.Core.References;

/// <summary>The read side of <see cref="ReferenceTempoProfile"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IReferenceTempoProfile
{
    /// <summary>The reference: a file's name or the web address it was downloaded from.</summary>
    string Source { get; }

    /// <summary>It was downloaded from a web address (yt-dlp).</summary>
    bool FromUrl { get; }

    /// <summary>When it was measured (UTC).</summary>
    DateTimeOffset MeasuredAtUtc { get; }

    /// <summary>How much of it was measured (seconds; at most <see cref="ReferenceLimits.MaxSeconds"/>).</summary>
    double Seconds { get; }

    /// <summary>Cuts found.</summary>
    int Cuts { get; }

    /// <summary>Cuts every 10 seconds.</summary>
    double CutsPer10Seconds { get; }

    /// <summary>The mean length of a shot (seconds).</summary>
    double AverageShotSeconds { get; }

    /// <summary>The share of shots with a camera move (0–1).</summary>
    double CameraShare { get; }

    /// <summary>Which way the camera moves most.</summary>
    CameraDirection CameraDirection { get; }

    /// <summary>How the camera moves start and stop.</summary>
    EaseShape Ease { get; }

    /// <summary>The mean lightness (CIELAB L, 0–100).</summary>
    double LabL { get; }

    /// <summary>The mean CIELAB a (green − / red +).</summary>
    double LabA { get; }

    /// <summary>The mean CIELAB b (blue − / yellow +).</summary>
    double LabB { get; }

    /// <summary>The mean brightness (0–1).</summary>
    double Brightness { get; }

    /// <summary>The mean saturation (0–1).</summary>
    double Saturation { get; }

    /// <summary>The main colours (#RRGGBB, most of the picture first; at most <see cref="ReferenceLimits.PaletteSize"/>).</summary>
    List<string> Palette { get; }

    /// <summary>It has sound louder than silence.</summary>
    bool HasSound { get; }

    /// <summary>The tempo of its beat grid (beats a minute; 0 = none found).</summary>
    double Bpm { get; }

    /// <summary>Its strongest moments as a share of its length (0–1, in order; at most <see cref="ReferenceLimits.Peaks"/>).</summary>
    List<double> Peaks { get; }
}
