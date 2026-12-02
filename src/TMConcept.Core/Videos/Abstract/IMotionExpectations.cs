namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="MotionExpectations"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMotionExpectations
{
    /// <summary>See <see cref="MotionExpectations.SceneStarts"/>.</summary>
    IReadOnlyList<double> SceneStarts { get; }

    /// <summary>See <see cref="MotionExpectations.Fades"/>.</summary>
    IReadOnlyList<double> Fades { get; }

    /// <summary>See <see cref="MotionExpectations.Still"/>.</summary>
    IReadOnlyList<(double From, double To)> Still { get; }

    /// <summary>See <see cref="MotionExpectations.Transitions"/>.</summary>
    IReadOnlyList<(double From, double To)>? Transitions { get; }
}
