using TMConcept.Core.Models;
using TMConcept.Core.Styles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// One choice of the Concept to video page that changes the video (S1, 28 Nov 2026, B4 of the code layout report): the template, the look,
/// the music and reference. Every section comes from DI and is shown by the view locator; the page loads, saves and follows them all the same
/// way and never knows one by name, so a new choice (the main music, effects, transitions) is a new section. As an
/// <see cref="IVideoChoiceSource"/> it gives its part of the video's settings (<see cref="IVideoSettingsProvider"/>).
/// </summary>
public interface IVideoChoiceSection : IVideoChoiceSource
{
    /// <summary>Where the section shows on the page.</summary>
    VideoChoicePlacement Placement { get; }

    /// <summary>The models a video with this choice needs, made ready with the step models before the queue starts (a music model).</summary>
    IReadOnlyList<CatalogModel> RequiredModels { get; }

    /// <summary>A change worth saving (not while the section is filled).</summary>
    event EventHandler? Changed;

    /// <summary>
    /// Fills the section from the profile's stored choice of <paramref name="scope"/>'s direction (plan 0.1.92; none = the default; nothing
    /// is saved by the filling).
    /// </summary>
    Task LoadAsync(Core.Profiles.ChoiceScope? scope, CancellationToken cancellationToken);

    /// <summary>Reads its lists again when the page is shown while a queue runs (the choice shown stays).</summary>
    Task RefreshAsync(CancellationToken cancellationToken);

    /// <summary>Saves the choice as it is shown for the profile in <paramref name="scope"/>'s direction.</summary>
    Task SaveAsync(Core.Profiles.ChoiceScope scope, CancellationToken cancellationToken);

    /// <summary>The page's settings as they are shown now changed (a note of the section may depend on another part; null = none whole).</summary>
    void Follow(IVideoSettings? preview);
}
