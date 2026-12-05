using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>A job as <see cref="IJobShape"/> sees it: its profile and its concept (null while there is none yet, stated by the caller: no default).</summary>
public sealed record JobShapeSource(IProfile Profile, IConcept? Concept) : IJobShapeSource
{
    /// <inheritdoc />
    public VideoFormat? MadeFormat => null;
}
