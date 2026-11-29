using System.Globalization;

namespace TMConcept.Core.Plans;

/// <summary>The common part of the plan prompt's parts: numbers are written the same in every culture, a missing context is a contract break.</summary>
public abstract class PlanPromptSectionBase : IPlanPromptSection
{
    /// <summary>Numbers in the prompt are written the same in every culture.</summary>
    protected static CultureInfo C => CultureInfo.InvariantCulture;

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public string Text(PlanPromptContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Write(context);
    }

    /// <summary>The part's own text.</summary>
    protected abstract string Write(PlanPromptContext context);
}
