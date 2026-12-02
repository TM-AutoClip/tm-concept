using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// Builds the card of one step of a page's model pickers (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): its title,
/// purpose and "Recommended" chip, its entries (none / off first, then the models in the one order of every model list), the "?" over the
/// list and the engines, showing the profile's saved choice (found by <see cref="ISavedChoiceMatcher"/>) with its effort, engine, speed and
/// voice. A card whose shown choice is not the saved one is marked so the next prepare saves it.
/// </summary>
public interface IStepRowFactory
{
    /// <summary>
    /// The card of <paramref name="step"/> for content in <paramref name="language"/>, with what the page load saw of this computer, showing
    /// <paramref name="saved"/> (null: nothing saved yet).
    /// </summary>
    StepModelRowViewModel Create(PipelineStep step, StepModelChoice? saved, string language, HardwareSnapshot hardware);
}
