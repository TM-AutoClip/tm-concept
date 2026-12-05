using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Architecture.Samples;

/// <summary>
/// Not findings: the shape read through <see cref="IJobShape"/>, a profile field written (a setter) and another profile field read.
/// </summary>
public sealed class JobShapeReadSample(IJobShape shape) : ISampleContract
{
    /// <inheritdoc />
    public int Value
    {
        get
        {
            var profile = new Profile { TargetSecondsHorizontal = 60, Format = VideoFormat.Horizontal };
            return shape.SecondsOf(new JobShapeSource(profile, null)) + profile.Name.Length;
        }
    }
}
