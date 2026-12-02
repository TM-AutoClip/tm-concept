using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// Whether the cards a process needs may start it (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): the checks that need
/// nothing from the user, then the licence prompts and the key gate of <see cref="IModelStartGate"/>. Each refusal says why on its card and
/// returns the reason for the page's status line; nothing is started or paid for.
/// </summary>
public interface IStepReadiness
{
    /// <summary>
    /// The first refusal of <paramref name="rows"/> without asking the user (an unavailable saved model, a required step without a model, a
    /// voice model without a voice, a local image model this card cannot run); null when none.
    /// </summary>
    string? Refusal(IReadOnlyList<StepModelRowViewModel> rows, HardwareSnapshot hardware);

    /// <summary>
    /// Asks for the terms each of <paramref name="rows"/> needs and has not got yet (the engine's licence: Remotion; a non-commercial model's
    /// licence; the Supertonic voice's OpenRAIL-M terms), card by card. The reason when one is declined (its card says it); null when all are
    /// accepted.
    /// </summary>
    Task<string?> LicensesAsync(IReadOnlyList<StepModelRowViewModel> rows);

    /// <summary>
    /// The key gate: every online provider of <paramref name="rows"/> needs a working API key (a missing one is asked for in a dialog, tested
    /// there). The reason when a provider still has none (the cards say it); null when every key is there.
    /// </summary>
    Task<string?> KeysAsync(IReadOnlyList<StepModelRowViewModel> rows, CancellationToken cancellationToken);
}
