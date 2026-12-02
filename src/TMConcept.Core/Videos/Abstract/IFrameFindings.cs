using TMConcept.Core.Engines;

namespace TMConcept.Core.Videos;

/// <summary>
/// The frame check of a rendered silent video (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>).
/// </summary>
public interface IFrameFindings
{
    /// <summary>
    /// One frame from the middle of each scene and each scene's image, sampled small; returns the findings of the scenes that fail (empty =
    /// passed) and how many scenes were checked. A sample that cannot be read is logged and its scene left out.
    /// </summary>
    Task<(IReadOnlyList<string> Findings, int Seen)> FindAsync(EngineRenderRequest request, CancellationToken cancellationToken);
}
