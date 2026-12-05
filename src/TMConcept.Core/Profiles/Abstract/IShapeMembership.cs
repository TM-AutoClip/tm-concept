using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Profiles;

/// <summary>
/// Which direction a concept and a made video belong to (plan 0.1.92; one place for the pages' filter of 0.1.91 and the topic memory): a
/// concept's through <see cref="IJobShape"/>, a made video's by the shape of its picture (<see cref="Frames.IFrameShapeCatalog.Of(int, int)"/>).
/// No branch on the direction.
/// </summary>
public interface IShapeMembership
{
    /// <summary>The direction of a made video's picture; null when the record has no picture size (it cannot be placed).</summary>
    VideoFormat? FormatOf(VideoRecord video);

    /// <summary>Whether <paramref name="concept"/> of <paramref name="profile"/> is a concept of <paramref name="format"/>.</summary>
    bool Holds(IProfile profile, IConcept concept, VideoFormat format);

    /// <summary>
    /// Whether the made <paramref name="video"/> belongs to <paramref name="format"/>; a record without a picture size belongs to every
    /// direction (hiding it would hide the user's video, and leaving it out of the topic memory would offer a made topic again).
    /// </summary>
    bool Holds(VideoRecord video, VideoFormat format);
}
