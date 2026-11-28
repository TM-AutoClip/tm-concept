namespace TMConcept.Core.Styles;

/// <summary>A template needs a name of at most <see cref="VideoStyleLimits.NameMax"/> characters.</summary>
public sealed class TemplateNameCheck : IChoiceCheck<VideoStyle>
{
    /// <inheritdoc />
    public IEnumerable<VideoStyleProblem> Check(VideoStyle value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var name = value.Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            yield return VideoStyleProblem.NameMissing;
        }
        else if (name.Length > VideoStyleLimits.NameMax)
        {
            yield return VideoStyleProblem.NameTooLong;
        }
    }
}
