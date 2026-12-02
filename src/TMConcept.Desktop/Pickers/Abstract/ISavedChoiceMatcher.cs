using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// Finds the entry of a step card that stands for the profile's saved choice (0.1.88, big classes 1: a part of
/// <see cref="StepPickerViewModel"/>). A saved model that is not offered now is never replaced on its own (0.1.17): it is shown as
/// unavailable with the reason and kept; only a voice that does not speak the profile's language gives way to the language's default voice.
/// </summary>
public interface ISavedChoiceMatcher
{
    /// <summary>
    /// The entry of <paramref name="row"/> for <paramref name="choice"/> (an unavailable entry is added to the row when the model is not
    /// offered); <paramref name="stale"/> is true when the entry shown is not the saved choice (it is saved again at the next prepare).
    /// </summary>
    StepOption Match(StepModelRowViewModel row, StepModelChoice? choice, string language, out bool stale);
}
