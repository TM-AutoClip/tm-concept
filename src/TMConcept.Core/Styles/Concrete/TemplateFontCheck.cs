namespace TMConcept.Core.Styles;

/// <summary>A template's font is a shipped one or one installed on this computer.</summary>
public sealed class TemplateFontCheck(IStyleTypography typography) : IChoiceCheck<VideoStyle>
{
    /// <inheritdoc />
    public IEnumerable<VideoStyleProblem> Check(VideoStyle value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (typography.FindFont(value.Identity.FontId) is null)
        {
            yield return VideoStyleProblem.UnknownFont;
        }
    }
}
