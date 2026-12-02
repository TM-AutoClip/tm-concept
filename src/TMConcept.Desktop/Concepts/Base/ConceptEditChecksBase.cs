using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Core.Text;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The edit's checks (<see cref="IConceptEditChecks"/>): the cleaning by the concept limits and the order of the save's checks (a title first,
/// then a text the scene format accepts); a subclass reads the scene format, says the problems and runs the word check.
/// </summary>
public abstract class ConceptEditChecksBase : IConceptEditChecks
{
    /// <inheritdoc />
    public (string Title, string Summary, string Content) Clean(string? headline, string? summary, string? text) => (
        TextClean.OneLine(headline, ConceptLimits.TitleHardMax),
        TextClean.OneLine(summary, ConceptLimits.SummaryMax),
        (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Trim());

    /// <inheritdoc />
    public string? Problem(string title, string content)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (title.Length == 0)
        {
            return NoTitle();
        }

        return Narrates(content) ? null : Invalid();
    }

    /// <inheritdoc />
    public abstract Task<string> LookAlikeAsync(Profile profile, ConceptCardViewModel card, string title, string summary);

    /// <summary>Whether the scene format accepts <paramref name="content"/> (it still has something to narrate).</summary>
    protected abstract bool Narrates(string content);

    /// <summary>The line of an empty title.</summary>
    protected abstract string NoTitle();

    /// <summary>The line of a text the scene format refuses.</summary>
    protected abstract string Invalid();
}
