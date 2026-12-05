using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A model picker a part holds without showing it (plan 0.1.94: "Kapağı yeniden üret" on the Produced page makes the version's cover models
/// ready the way a new version does): it loads the saved choices of some steps for a direction, then makes them ready
/// (<see cref="IModelChoices.PrepareAsync"/>: install, key and licence in their dialogs). A part depends on this, not on
/// <see cref="StepPickerViewModel"/>.
/// </summary>
public interface IStepModelPicker : IModelChoices
{
    /// <summary>Loads the saved choices of <paramref name="stepCodes"/> for <paramref name="scope"/>, voices of <paramref name="language"/>.</summary>
    Task LoadAsync(ChoiceScope? scope, string language, IReadOnlyList<string> stepCodes);

    /// <summary>The choice of <paramref name="step"/> as it would be saved (null when the step is not loaded).</summary>
    StepModelChoice? Choice(string step);
}
