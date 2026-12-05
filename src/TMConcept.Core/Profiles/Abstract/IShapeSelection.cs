using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Profiles;

/// <summary>
/// The "Dikey | Yatay" choice on top of the pages (plan 0.1.91): one direction per profile, kept as the profile's last chosen direction
/// (<see cref="IProfile.Format"/>, no new column), so a new concept is written in it and a channel-wide estimate uses its length. Every page
/// asks this one service which concepts and videos the chosen direction shows; the lists are filtered in memory, never read again.
/// </summary>
public interface IShapeSelection
{
    /// <summary>A profile's selection changed (raised after it was written, on the thread of the change).</summary>
    event EventHandler<ShapeSelectionChange>? Changed;

    /// <summary>The direction chosen for <paramref name="profile"/>.</summary>
    VideoFormat Of(IProfile profile);

    /// <summary>
    /// Chooses <paramref name="format"/> for <paramref name="profile"/> and writes only that direction of the profile (no other field, not told as a settings write); nothing happens when it is chosen
    /// already. A failed write puts the old direction back and throws (nothing is told then).
    /// </summary>
    Task SelectAsync(Profile profile, VideoFormat format, CancellationToken cancellationToken);

    /// <summary>Whether <paramref name="concept"/> of <paramref name="profile"/> belongs to the chosen direction (the concept's own direction).</summary>
    bool Shows(IProfile profile, IConcept concept);

    /// <summary>
    /// Whether the made <paramref name="video"/> of <paramref name="profile"/> belongs to the chosen direction (the shape of its picture); a
    /// record without a picture size is shown in every direction (it cannot be placed, and hiding it would hide the user's video).
    /// </summary>
    bool Shows(IProfile profile, VideoRecord video);
}
