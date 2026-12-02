using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// 28 Nov 2026: the concept is written for no style; a storytelling look (the stick-figure narrator) adapts the scenes here. Nothing for a
/// look without scene guidance.
/// </summary>
public sealed class CodeUserLookSection(Styles.IDrawStyleCatalog drawStyles) : VideoCodeUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 40;

    /// <inheritdoc />
    protected override string Write(RenderInput input, string frame) =>
        drawStyles.SceneGuidanceOfKey(input.Style?.DrawStyle) is { Length: > 0 } guidance
            ? "Adapt the scenes to this look: " + guidance + "\n"
            : string.Empty;
}
