using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The on-screen text boost of a video with readable text (0.1.88, big classes 3: a part of the video assembly, was in
/// <see cref="VideoAssembler"/>).
/// </summary>
public interface ITextBoost
{
    /// <summary>
    /// Measures every scene image of <paramref name="input"/> (in <paramref name="work"/>'s project) against the text colour and sets the
    /// strongest need as the input's outline boost; nothing for an input without readable text.
    /// </summary>
    Task BoostAsync(RenderInput input, string work, CancellationToken cancellationToken);
}
