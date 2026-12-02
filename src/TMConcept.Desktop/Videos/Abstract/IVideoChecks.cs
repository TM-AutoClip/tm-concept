using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// What is missing before the video page produces (F16, 0.1.49; 0.1.88, big classes 1: a part of <see cref="VideoViewModel"/>): the
/// checklist's gaps by name (a required gap turns "Produce in order" off) and the refusal when it is pressed anyway.
/// </summary>
public interface IVideoChecks
{
    /// <summary>The page's checklist (its rows, skip and fix).</summary>
    ProductionChecklistViewModel Checklist { get; }

    /// <summary>
    /// Reads what the checklist needs off the window's thread (the keys, the template's music file, the pronunciation dictionary) and shows
    /// the gaps. A newer check wins over an older one that ends later. Never throws (a failure is logged; the list keeps what it showed).
    /// </summary>
    Task CheckAsync(IModelChoices models);

    /// <summary>
    /// What must still be chosen before anything is produced: a code model and a template; null when both are (the same rule as the
    /// checklist's required gaps).
    /// </summary>
    string? MissingChoice(IModelChoices models);
}
