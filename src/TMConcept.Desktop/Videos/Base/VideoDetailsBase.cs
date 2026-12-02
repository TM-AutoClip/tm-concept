using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// A version's details (<see cref="IVideoDetails"/>): the texts (read from the database and the quality report) and the scenes (read from the
/// version folder) are two jobs; a subclass does each.
/// </summary>
public abstract class VideoDetailsBase : IVideoDetails
{
    /// <inheritdoc />
    public async Task<(string Details, string Concept, IReadOnlyList<SceneText> Scenes)> ReadAsync(VideoRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        var (details, concept) = await TextsAsync(row).ConfigureAwait(true);
        return (details, concept, Scenes(row));
    }

    /// <summary>The details and the concept text of <paramref name="row"/>.</summary>
    protected abstract Task<(string Details, string Concept)> TextsAsync(VideoRowViewModel row);

    /// <summary>The scenes of <paramref name="row"/> as it was rendered (none when its kept render input is missing or unreadable).</summary>
    protected abstract IReadOnlyList<SceneText> Scenes(VideoRowViewModel row);
}
