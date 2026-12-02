using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The choices on one line for the folded models bar (0.1.13; 0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): "Code:
/// Claude Sonnet 5.5 (medium) · Engine: HyperFrames · Images: off · Voice: Kokoro af_heart", in the interface language.
/// </summary>
public interface IStepSummary
{
    /// <summary>The line of <paramref name="rows"/>.</summary>
    string Of(IEnumerable<StepModelRowViewModel> rows);
}
