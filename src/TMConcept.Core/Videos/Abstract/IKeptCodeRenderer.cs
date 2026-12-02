using TMConcept.Core.Engines;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// F without a model (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>): the kept code rendered again
/// with a new input.
/// </summary>
public interface IKeptCodeRenderer
{
    /// <summary>The kept <paramref name="code"/> written with the new <paramref name="input"/> and rendered once (no repair).</summary>
    Task<RenderOutcome> RenderAsync(IVideoEngine engine, string code, VideoOptions options, RenderInput input, string work,
        IVideoStepProgress steps, CancellationToken cancellationToken);
}
