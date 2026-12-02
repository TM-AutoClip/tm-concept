namespace TMConcept.Core.Videos;

/// <summary>
/// The look sentence: without a template the look before templates (one accent colour on the background, the theme's text colour); with a
/// template only the shared design words (the template block says the rest).
/// </summary>
public sealed class CodeLookSection : VideoCodePromptSectionBase
{
    /// <summary>The design sentence of a video without a template (the look before templates).</summary>
    private const string FreeDesign = """
        Design: big readable text, safe margins (8 %), smooth easing, one accent colour (theme.accent) on the background colour
        (theme.background), text colour theme.text. Each scene shows its "visual" idea.
        """;

    private const string TemplateDesign = "Design: big readable text, smooth easing. Each scene shows its \"visual\" idea.";

    /// <inheritdoc />
    public override int Order => 30;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => context.Style is null ? FreeDesign : TemplateDesign;
}
