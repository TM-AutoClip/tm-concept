using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The shape of a job (plan 0.1.89, the orientation prep): its direction (vertical or horizontal) and its target length in seconds. Video,
/// plan and concept code reads both only through this contract, never from <see cref="IProfile.Format"/> or its length fields
/// (<see cref="IProfile.TargetSecondsVertical"/>, <see cref="IProfile.TargetSecondsHorizontal"/>; architecture test <c>JobShapeReadTests</c>).
/// Every reader passes the whole job it knows
/// (<see cref="IJobShapeSource"/>: the profile and, when there is one, the concept), so moving the source (0.1.90: the concept carries its
/// own direction and length; 0.1.91: the direction chosen on the page for a concept not written yet) is one new class registered in place of
/// the old one and no reader changes. The profile editor and the channel inspiration still write the profile's own fields.
/// </summary>
public interface IJobShape
{
    /// <summary>The direction of <paramref name="job"/>.</summary>
    VideoFormat FormatOf(IJobShapeSource job);

    /// <summary>The target length in seconds of <paramref name="job"/>.</summary>
    int SecondsOf(IJobShapeSource job);
}
