using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// Makes the video page's choices ready for its queue and saves them for the profile (0.1.88, big classes 1: a part of
/// <see cref="VideoViewModel"/>): the code model is required; the image model and the voice only when chosen; the quality check only when
/// the template reviews; ffmpeg and the engine always (one confirmation for every download). The concept model is not made ready here: a
/// video does not use it.
/// </summary>
public interface IVideoPreparation
{
    /// <summary>
    /// Makes <paramref name="models"/>' choices and <paramref name="sectionModels"/> (the models the video choices need) ready; null when they
    /// are, else why not (declined, failed or cancelled: nothing is made or paid for).
    /// </summary>
    Task<string?> PrepareAsync(IModelChoices models, IReadOnlyList<CatalogModel> sectionModels, CancellationToken cancellationToken);
}
