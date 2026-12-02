namespace TMConcept.Core.Videos;

/// <summary>
/// The engine's short usage guide for this model, first of all (1 Dec 2026, <see cref="Engines.IVideoEngine.GuideOf"/>: Three.js free code, and
/// HyperFrames for a model that is not local while the local three.js is installed); an empty line follows it. Not there when the engine has none.
/// </summary>
public sealed class CodeGuideSection : VideoCodePromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 0;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) =>
        context.Engine.GuideOf(context.Local) is { Length: > 0 } usage ? usage.TrimEnd() + "\n" : null;
}
