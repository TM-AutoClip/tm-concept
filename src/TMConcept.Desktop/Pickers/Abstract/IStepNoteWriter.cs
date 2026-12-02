using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// Writes the note under a step card (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): what an off step means, how the
/// engine writes the code, the voice's terms, the licence, graphics card memory, a key that will be asked for and a pending install, in one
/// colour (red over orange over yellow over green).
/// </summary>
public interface IStepNoteWriter
{
    /// <summary>Writes <paramref name="row"/>'s note and its colour for what it shows now.</summary>
    Task WriteAsync(StepModelRowViewModel row);
}
