using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The job shape of 0.1.89: the profile's own direction and target length, as every reader took them before (no behaviour change; the
/// concept is not read yet). 0.1.90 replaces it with the concept's shape; this is the one class that still reads the two profile fields for
/// a job.
/// </summary>
public sealed class ProfileJobShape : JobShapeBase
{
    /// <inheritdoc />
    protected override VideoFormat ReadFormat(IJobShapeSource job) => job.Profile.Format;

    /// <inheritdoc />
    protected override int ReadSeconds(IJobShapeSource job) => job.Profile.TargetSeconds;
}
