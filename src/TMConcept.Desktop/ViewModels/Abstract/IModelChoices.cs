using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// What a page's parts read of its model pickers (0.1.88, big classes 1: the video page's estimate, checks and preparation depend on this,
/// not on <see cref="StepPickerViewModel"/>): the card and model of a step, and making the choices ready for a process.
/// </summary>
public interface IModelChoices
{
    /// <summary>Why the last <see cref="PrepareAsync"/> did not start the process (empty when it did).</summary>
    string Status { get; }

    /// <summary>The card of a step (null when the page does not show it).</summary>
    StepModelRowViewModel? Row(string step);

    /// <summary>The model chosen for a step now (null = none / off).</summary>
    CatalogModel? Model(string step);

    /// <summary>Makes the choices of <paramref name="needed"/> ready for a process (see <see cref="StepPickerViewModel.PrepareAsync"/>).</summary>
    Task<bool> PrepareAsync(IReadOnlyList<string> needed, string purposeKey, CancellationToken cancellationToken,
        IReadOnlyList<string>? components = null, IReadOnlyList<CatalogModel>? models = null);
}
