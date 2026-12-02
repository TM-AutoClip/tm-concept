using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// E + F of a video whose scenes are drawn by code a model writes (0.1.88, big classes 3: a part of the video assembly, was in
/// <see cref="VideoAssembler"/>): the code with its checks and one repair, the render with one repair, the frame check.
/// </summary>
public interface ICodeRenderer
{
    /// <summary>The video code from <paramref name="codeModel"/> for <paramref name="input"/>, written and rendered (see <see cref="CodeRenderer"/>).</summary>
    Task<RenderOutcome> RenderAsync(IVideoEngine engine, ResolvedModel codeModel, VideoOptions options, RenderInput input, string work, Guid id,
        IVideoStepProgress steps, CancellationToken cancellationToken);
}
