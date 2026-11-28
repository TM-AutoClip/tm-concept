namespace TMConcept.Core.Styles;

/// <summary>Every enum value of a template is a known one (a damaged or hand-edited document).</summary>
public sealed class TemplateValuesCheck : IChoiceCheck<VideoStyle>
{
    /// <inheritdoc />
    public IEnumerable<VideoStyleProblem> Check(VideoStyle value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!Enum.IsDefined(value.Identity.TitleStyle) || !Enum.IsDefined(value.Identity.TitlePosition) || !Enum.IsDefined(value.Identity.Closing) ||
            !Enum.IsDefined(value.Identity.ClosingPhrase) || !Enum.IsDefined(value.Identity.ClosingPlatform) || !Enum.IsDefined(value.Identity.FontEmphasis) ||
            !Enum.IsDefined(value.Production.Tempo))
        {
            yield return VideoStyleProblem.UnknownValue;
        }
    }
}
