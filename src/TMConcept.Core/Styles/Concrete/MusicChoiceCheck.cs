using TMConcept.Core.Music;

namespace TMConcept.Core.Styles;

/// <summary>
/// A profile's background music can be used (0.1.44–0.1.54 rules, a check of its own since S1): a known source, and what its source asks
/// (S2, 28 Nov 2026: <see cref="IMusicSourceHandler.Check"/>; an own file, an Openverse track or a track of the user's collection has its
/// file; generated music has its model).
/// </summary>
public sealed class MusicChoiceCheck(IMusicSourceCatalog sources) : IChoiceCheck<VideoMedia>
{
    /// <inheritdoc />
    public IEnumerable<VideoStyleProblem> Check(VideoMedia value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var music = value.Music ?? new VideoMusic();
        return sources.Find(music.Source) is { } handler ? handler.Check(music) : [VideoStyleProblem.UnknownValue];
    }
}
