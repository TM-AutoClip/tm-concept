namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanPromptContext"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanPromptContext
{
    /// <summary>See <see cref="PlanPromptContext.Motion"/>.</summary>
    Styles.IMotionProfile Motion { get; }

    /// <summary>See <see cref="PlanPromptContext.Tempo"/>.</summary>
    Speech.ITempoProfile Tempo { get; }

    /// <summary>See <see cref="PlanPromptContext.StyleFamilies"/>.</summary>
    IReadOnlyList<string> StyleFamilies { get; }

    /// <summary>See <see cref="PlanPromptContext.Length"/>.</summary>
    Lengths.IVideoLength? Length { get; }

    /// <summary>See <see cref="PlanPromptContext.Music"/>.</summary>
    bool Music { get; }

    /// <summary>See <see cref="PlanPromptContext.Target"/>.</summary>
    Speech.TempoTarget? Target { get; }

    /// <summary>See <see cref="PlanPromptContext.Frame"/>.</summary>
    Frames.VideoFrame? Frame { get; }

    /// <summary>See <see cref="PlanPromptContext.KindLines"/>.</summary>
    string KindLines { get; }

    /// <summary>See <see cref="PlanPromptContext.Seconds"/>.</summary>
    double Seconds { get; }

    /// <summary>See <see cref="PlanPromptContext.MusicGuide"/>.</summary>
    TMConcept.Core.Music.IMusicGuide? MusicGuide { get; }

    /// <summary>The lowest y of a box or text point with subtitles on (the frame's, else <see cref="PlanLimits.SubtitleTop"/>).</summary>
    double TextBottom { get; }
}
