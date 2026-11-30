namespace TMConcept.Core.Lengths;

/// <summary>The common part of the video lengths: the check's tolerance and, unless the length says otherwise, no plan line.</summary>
public abstract class VideoLengthBase : IVideoLength
{
    /// <inheritdoc />
    public abstract string Key { get; }

    /// <inheritdoc />
    public abstract int FromSeconds { get; }

    /// <inheritdoc />
    public abstract double SecondsPerScene { get; }

    /// <inheritdoc />
    public abstract double MaxSceneSeconds { get; }

    /// <inheritdoc />
    public virtual double ToleranceShare => 0.2;

    /// <inheritdoc />
    public abstract int PlanScenesPerCall { get; }

    /// <inheritdoc />
    public virtual string PlanLine(double seconds) => string.Empty;
}
