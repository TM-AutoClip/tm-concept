using System.Globalization;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="MotionFinding"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMotionFinding
{
    /// <summary>See <see cref="MotionFinding.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="MotionFinding.From"/>.</summary>
    double From { get; }

    /// <summary>See <see cref="MotionFinding.To"/>.</summary>
    double To { get; }

    /// <summary>The moment a frame strip shows (the middle of a freeze, the start of anything else).</summary>
    double StripAt { get; }

    /// <summary>How long its strip covers: a freeze, a fade or the end over <see cref="MotionCheckLimits.WideStripSeconds"/>; a cut, a black frame or a flash frame by frame (0: a short flash could fall between spaced frames).</summary>
    double StripSeconds { get; }

    /// <summary>The file name of its frame strip.</summary>
    string StripName { get; }
}
