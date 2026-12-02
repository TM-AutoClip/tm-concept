using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>The video's line: title, size, frame rate, length and scene count.</summary>
public sealed class CodeUserVideoSection : VideoCodeUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 10;

    /// <inheritdoc />
    protected override string Write(RenderInput input, string frame) =>
        string.Create(C, $"Video: «{Clean(input.Title)}», {input.Width}×{input.Height}, {input.Fps} fps, {input.DurationSeconds:0.##} s, {input.Scenes.Count} scenes.\n");
}
