using System.Globalization;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityFinding"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityFinding
{
    /// <summary>See <see cref="QualityFinding.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="QualityFinding.Severity"/>.</summary>
    QualitySeverity Severity { get; }

    /// <summary>See <see cref="QualityFinding.Problem"/>.</summary>
    string Problem { get; }
}
