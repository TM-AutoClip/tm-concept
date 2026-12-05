using TMConcept.Core.Concepts;
using TMConcept.Core.Frames;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Profiles;

/// <summary>The app's <see cref="IShapeMembership"/>: the job shape of a concept, the picture shape of a made video.</summary>
public sealed class ShapeMembership(IJobShape shapes, IFrameShapeCatalog frames) : IShapeMembership
{
    /// <inheritdoc />
    public VideoFormat? FormatOf(VideoRecord video)
    {
        ArgumentNullException.ThrowIfNull(video);
        return video.Width <= 0 || video.Height <= 0 ? null : frames.Of(video.Width, video.Height).Format;
    }

    /// <inheritdoc />
    public bool Holds(IProfile profile, IConcept concept, VideoFormat format)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(concept);
        return shapes.FormatOf(new JobShapeSource(profile, concept)) == format;
    }

    /// <inheritdoc />
    public bool Holds(VideoRecord video, VideoFormat format) => FormatOf(video) is not { } made || made == format;
}
