using TMConcept.Core.Speech;

namespace TMConcept.Core.Music;

/// <summary>
/// Chooses a library track for a video from its scenes' music hints (code layout 2: a service from DI, it decides; was a static class).
/// </summary>
public interface IMusicMatcher
{
    /// <summary>The best track of <paramref name="tracks"/>; <c>null</c> when there is none.</summary>
    MusicChoice? Choose(IReadOnlyList<MusicTrack> tracks, IEnumerable<MusicHint?> hints, ITempoProfile tempo);

    /// <summary>The tempo word of a track's beats per minute (<see cref="MusicTags.SlowBelowBpm"/>, <see cref="MusicTags.FastAboveBpm"/>).</summary>
    string TempoOf(int bpm);

    /// <summary>The score of one track (<see cref="MusicMatcher"/>).</summary>
    int Score(MusicTrack track, string mood, IReadOnlyList<string> moods, string style, string tempo);
}
