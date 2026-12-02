using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The order of the match (<see cref="ISavedChoiceMatcher"/>): nothing saved or "off" is the first entry, an offered model is its entry;
/// otherwise a subclass decides between a stand-in and the unavailable entry.
/// </summary>
public abstract class SavedChoiceMatcherBase : ISavedChoiceMatcher
{
    /// <inheritdoc />
    public StepOption Match(StepModelRowViewModel row, StepModelChoice? choice, string language, out bool stale)
    {
        ArgumentNullException.ThrowIfNull(row);
        stale = false;
        if (StepModelResolver.IsOff(choice))
        {
            return row.Options[0];
        }

        if (row.Options.FirstOrDefault(o => o.Model is { } m && m.Provider == choice!.Provider && m.Id == choice.Model) is { } found)
        {
            return found;
        }

        return NotOffered(row, choice!, language, out stale);
    }

    /// <summary>The entry shown for a saved model the row does not offer now.</summary>
    protected abstract StepOption NotOffered(StepModelRowViewModel row, StepModelChoice choice, string language, out bool stale);
}
