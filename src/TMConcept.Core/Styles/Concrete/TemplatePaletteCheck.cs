namespace TMConcept.Core.Styles;

/// <summary>A template's palette is a known one, or its own colours are there and readable (<see cref="PaletteDesigner.Check"/>).</summary>
public sealed class TemplatePaletteCheck : IChoiceCheck<VideoStyle>
{
    /// <inheritdoc />
    public IEnumerable<VideoStyleProblem> Check(VideoStyle value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Identity.PaletteId == VideoPalettes.CustomId)
        {
            if (value.Identity.CustomPalette is null)
            {
                yield return VideoStyleProblem.UnknownPalette;
            }
            else if (!PaletteDesigner.Check(value.Identity.CustomPalette).Ok)
            {
                yield return VideoStyleProblem.PaletteContrast;
            }
        }
        else if (VideoStyleRules.FindPalette(value.Identity.PaletteId) is null)
        {
            yield return VideoStyleProblem.UnknownPalette;
        }
    }
}
