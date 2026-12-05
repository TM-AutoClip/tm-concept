using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// What a step card stands for as a saved choice (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): the choice it would be
/// saved as, the key that tells whether it changed since it was loaded or saved, and what it is written as in the log.
/// </summary>
public interface IStepChoiceCodec
{
    /// <summary>
    /// The choice <paramref name="row"/> shows now for <paramref name="scope"/>'s profile and direction (plan 0.1.92; null = nothing chosen for
    /// a required step).
    /// </summary>
    StepModelChoice? Desired(StepModelRowViewModel row, Core.Profiles.ChoiceScope? scope);

    /// <summary>The key of what <paramref name="row"/> shows (model, effort, engine, voice, speed): equal keys = nothing to save.</summary>
    string Key(StepModelRowViewModel row);

    /// <summary>What <paramref name="row"/> will be saved as, for the log (no personal data: model codes, effort, engine, speed).</summary>
    string Describe(StepModelRowViewModel row);

    /// <summary>A copy of a saved choice (an unavailable entry keeps it exactly as it was saved).</summary>
    StepModelChoice Clone(StepModelChoice choice);
}
