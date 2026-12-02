namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityFrame"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityFrame
{
    /// <summary>See <see cref="QualityFrame.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="QualityFrame.Seconds"/>.</summary>
    double Seconds { get; }

    /// <summary>See <see cref="QualityFrame.Moment"/>.</summary>
    string Moment { get; }
}
