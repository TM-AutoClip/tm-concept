using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The components a step card needs (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>, shared by its note and its
/// preparation): a local model's own, and the engine when a video code model is chosen.
/// </summary>
public interface IStepRequirements
{
    /// <summary>The component codes <paramref name="row"/>'s choice needs (none without a model).</summary>
    IReadOnlyList<string> Of(StepModelRowViewModel row);

    /// <summary>Whether something <paramref name="row"/> needs is not on this computer (a component removed meanwhile, or a half-finished install).</summary>
    bool NeedsInstall(StepModelRowViewModel row);
}
