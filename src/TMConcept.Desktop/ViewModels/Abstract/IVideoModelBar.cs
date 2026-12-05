using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The video page's models bar (0.1.88, big classes 1: a part of <see cref="VideoViewModel"/>): the folded line with the page's models, the
/// model cards it unfolds and the video choices (S1: sections from DI, <see cref="IVideoChoiceSection"/>; the bar never knows one by name).
/// Every change of a choice is saved for the profile in the order it was made; a video that starts right after a change waits for it
/// (<see cref="Saves"/>).
/// </summary>
public interface IVideoModelBar : IViewModel
{
    /// <summary>
    /// The page's model pickers (the profile's last choices). The concrete picker: its views (the summary bar, the cards) are typed on it.
    /// </summary>
    StepPickerViewModel Picker { get; }

    /// <summary>
    /// "Kapak da üret" (plan 0.1.94): shown next to night mode, it follows the bar's cover models; turning it tells the page as a changed choice does.
    /// </summary>
    ICoverSwitchViewModel Cover { get; }

    /// <summary>The video choices shown in the page's bar (the template).</summary>
    IReadOnlyList<IVideoChoiceSection> BarSections { get; }

    /// <summary>The video choices shown under the model cards (the look, then the reference video and the music; 0.1.54).</summary>
    IReadOnlyList<IVideoChoiceSection> ModelSections { get; }

    /// <summary>The models the video choices need (the profile's music model, 0.1.55), made ready with the step models.</summary>
    IReadOnlyList<CatalogModel> RequiredModels { get; }

    /// <summary>Whether the model cards are unfolded (folded when the page opens).</summary>
    bool ModelsOpen { get; set; }

    /// <summary>Folds the model cards (their Close button, a click beside them).</summary>
    IRelayCommand CloseModelsCommand { get; }

    /// <summary>The saves of the choices changed so far, in their order (a finished task when none waits).</summary>
    Task Saves { get; }

    /// <summary>
    /// Starts listening to the choices (once): a saved choice and a model changed by the user call <paramref name="afterChange"/> (the page's
    /// estimate and checklist); the bar's work runs through <paramref name="guard"/>, which logs a failure and shows it on the page.
    /// </summary>
    void Attach(Func<Task> afterChange, Func<Func<Task>, Task> guard);

    /// <summary>Shows the profile's models and video choices (after the choices changed a moment ago are stored).</summary>
    Task LoadAsync();

    /// <summary>Reads the choices' lists again (templates, own music) and lets every section follow the settings shown now.</summary>
    Task RefreshAsync();
}
