using System.Globalization;

namespace TMConcept.Core.Plans;

/// <summary>
/// The common part of the plan prompt's user parts: numbers are written the same in every culture, a text from the concept is one line in
/// « » quotes (its own quotes turned into plain ones), a missing context is a contract break.
/// </summary>
public abstract class PlanUserSectionBase : IPlanUserSection
{
    /// <summary>Numbers in the prompt are written the same in every culture.</summary>
    protected static CultureInfo C => CultureInfo.InvariantCulture;

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public string Text(PlanUserContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Write(context);
    }

    /// <summary>The part's own text.</summary>
    protected abstract string Write(PlanUserContext context);

    /// <summary>A text from the concept as one line of at most <paramref name="max"/> characters for « » quotes.</summary>
    protected static string Clean(string text, int max) =>
        Core.Text.TextClean.OneLine(text, max).Replace("«", "\"", StringComparison.Ordinal).Replace("»", "\"", StringComparison.Ordinal);
}
