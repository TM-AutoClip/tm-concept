using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The frame's line right after the video's size (0.1.71, <see cref="Frames.IFrameShape.CodeLine"/>: its shape, how to lay scenes out in it
/// and, with subtitles, their bottom share); nothing when there is none.
/// </summary>
public sealed class CodeUserFrameSection : VideoCodeUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 20;

    /// <inheritdoc />
    protected override string Write(RenderInput input, string frame) => frame.Length > 0 ? frame + "\n" : string.Empty;
}
