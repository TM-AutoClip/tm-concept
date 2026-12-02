using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The components of a card (<see cref="IStepRequirements"/>): whether one is missing is asked of each code; a subclass lists the codes and
/// answers for one code.
/// </summary>
public abstract class StepRequirementsBase : IStepRequirements
{
    /// <inheritdoc />
    public abstract IReadOnlyList<string> Of(StepModelRowViewModel row);

    /// <inheritdoc />
    public bool NeedsInstall(StepModelRowViewModel row) => Of(row).Any(Missing);

    /// <summary>Whether the component <paramref name="code"/> is known and not ready on this computer.</summary>
    protected abstract bool Missing(string code);
}
