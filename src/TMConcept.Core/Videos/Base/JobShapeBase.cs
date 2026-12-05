using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>
/// <see cref="IJobShape"/>'s common part: the argument check of both reads (a job always has a profile); where the direction and the length
/// come from is the subclass's (<see cref="ReadFormat"/>, <see cref="ReadSeconds"/>).
/// </summary>
public abstract class JobShapeBase : IJobShape
{
    /// <inheritdoc />
    public VideoFormat FormatOf(IJobShapeSource job)
    {
        Check(job);
        return ReadFormat(job);
    }

    /// <inheritdoc />
    public int SecondsOf(IJobShapeSource job)
    {
        Check(job);
        return ReadSeconds(job);
    }

    /// <summary>The direction of <paramref name="job"/> (checked: it and its profile are there).</summary>
    protected abstract VideoFormat ReadFormat(IJobShapeSource job);

    /// <summary>The target length in seconds of <paramref name="job"/> (checked: it and its profile are there).</summary>
    protected abstract int ReadSeconds(IJobShapeSource job);

    private static void Check(IJobShapeSource job)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(job.Profile, nameof(job) + "." + nameof(job.Profile));
    }
}
