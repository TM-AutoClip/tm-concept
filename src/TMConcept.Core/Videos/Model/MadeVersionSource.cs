using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>
/// A new version of a made video as <see cref="IJobShape"/> sees it (plan 0.1.90): its profile, its concept (null when the video has none any
/// more, stated by the caller) and the direction its picture already has (<see cref="Frames.IFrameShapeCatalog.Of(int, int)"/> of the kept
/// size), never the profile's last chosen direction. With the concept, a version made in the concept's direction keeps the concept's own
/// length, as the first version did (review of 0.1.90), even when the profile's length of that direction changed since.
/// </summary>
public sealed record MadeVersionSource(IProfile Profile, IConcept? Concept, VideoFormat Made) : IJobShapeSource
{
    /// <inheritdoc />
    public VideoFormat? MadeFormat => Made;
}
