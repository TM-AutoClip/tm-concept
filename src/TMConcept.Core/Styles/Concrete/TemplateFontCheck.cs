namespace TMConcept.Core.Styles;

/// <summary>A template's font is a shipped one or one installed on this computer.</summary>
public sealed class TemplateFontCheck : IChoiceCheck<VideoStyle>
{
    /// <inheritdoc />
    public IEnumerable<VideoStyleProblem> Check(VideoStyle value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (VideoStyleRules.FindFont(value.Identity.FontId) is null)
        {
            yield return VideoStyleProblem.UnknownFont;
        }
    }
}
