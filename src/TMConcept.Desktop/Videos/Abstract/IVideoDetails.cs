using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// What the Produced page shows about a version (big classes 2: a part of <see cref="ProducedViewModel"/>): the details (engine, size, models,
/// the cost per step with the concept share and the concept's AI edits, warnings, the quality report, the folder), the concept it was made
/// from with the code prompt version, and the narration scene by scene as it was rendered.
/// </summary>
public interface IVideoDetails
{
    /// <summary>
    /// The details, the concept text and the scenes of <paramref name="row"/> (no scenes when its kept render input is missing or unreadable;
    /// the reason is logged). Database and file errors are thrown to the page, which shows them.
    /// </summary>
    Task<(string Details, string Concept, IReadOnlyList<SceneText> Scenes)> ReadAsync(VideoRowViewModel row);
}
