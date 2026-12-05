using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The job shape of plan 0.1.90: the direction is the job's own. A made version keeps the direction of its picture
/// (<see cref="IJobShapeSource.MadeFormat"/>); a job with a concept takes the concept's direction and length; a job without one yet (a concept
/// being written, a topic, a channel-wide estimate) takes the profile's last chosen direction. A length the concept does not carry for that
/// direction is the profile's own length of it, read through the shape (<see cref="Frames.IFrameShape.SecondsOf"/>), so no branch on the
/// direction is written here.
/// </summary>
public sealed class ConceptJobShape(Frames.IFrameShapeCatalog frames) : JobShapeBase
{
    /// <inheritdoc />
    protected override VideoFormat ReadFormat(IJobShapeSource job) => job.MadeFormat ?? job.Concept?.Format ?? job.Profile.Format;

    /// <inheritdoc />
    protected override int ReadSeconds(IJobShapeSource job)
    {
        var format = ReadFormat(job);
        return job.Concept is { TargetSeconds: > 0 } concept && concept.Format == format
            ? concept.TargetSeconds
            : frames.Of(format).SecondsOf(job.Profile);
    }
}
