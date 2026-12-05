using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>
/// What <see cref="IJobShape"/> reads a job's shape from (0.1.89 review): the job's profile and, once the job has one, its concept. A reader
/// hands over everything it knows about the job, so a later shape that takes the direction and the length from the concept (0.1.90) or from
/// the direction chosen on the page (0.1.91, a service of that shape, per profile) needs no change in any reader.
/// </summary>
public interface IJobShapeSource
{
    /// <summary>The job's profile (channel).</summary>
    IProfile Profile { get; }

    /// <summary>The job's concept; null while there is none yet (a concept being written, a topic, a channel-wide estimate).</summary>
    IConcept? Concept { get; }

    /// <summary>
    /// The direction the job is already made in (plan 0.1.90: a new version of a made video keeps its picture's shape,
    /// <see cref="Frames.IFrameShapeCatalog.Of(int, int)"/>); null for a job not made yet.
    /// </summary>
    VideoFormat? MadeFormat { get; }
}
