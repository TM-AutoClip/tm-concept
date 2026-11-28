namespace TMConcept.Core.Styles;

/// <summary>
/// A profile's background music can be used (0.1.44–0.1.54 rules, a check of its own since S1): a known source; an own file, an Openverse
/// track or a track of the user's collection has its file; generated music has its model.
/// </summary>
public sealed class MusicChoiceCheck : IChoiceCheck<VideoMedia>
{
    /// <inheritdoc />
    public IEnumerable<VideoStyleProblem> Check(VideoMedia value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var music = value.Music ?? new VideoMusic();
        if (!Enum.IsDefined(music.Source))
        {
            yield return VideoStyleProblem.UnknownValue;
        }

        if (music is { Source: MusicSource.OwnFile } && string.IsNullOrWhiteSpace(music.File))
        {
            yield return VideoStyleProblem.MusicFileMissing;
        }

        // 0.1.45: a track picked from an Openverse search keeps its download's path; without one it cannot be used.
        if (music is { Source: MusicSource.Library, Track: { } track } && track.Id.StartsWith(Music.MusicLibraryRules.OpenversePrefix, StringComparison.Ordinal)
            && string.IsNullOrWhiteSpace(track.File))
        {
            yield return VideoStyleProblem.MusicFileMissing;
        }

        // 0.1.54: a track of the user's collection needs its file.
        if (music is { Source: MusicSource.MyMusic } && (music.Track is null || string.IsNullOrWhiteSpace(music.Track.File)))
        {
            yield return VideoStyleProblem.MusicFileMissing;
        }

        // 0.1.46: generated music needs its model.
        if (music is { Source: MusicSource.GenerateLocal or MusicSource.GenerateOnline } && string.IsNullOrWhiteSpace(music.Generator))
        {
            yield return VideoStyleProblem.MusicModelMissing;
        }
    }
}
