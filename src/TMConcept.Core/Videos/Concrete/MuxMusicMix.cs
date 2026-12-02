using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;
using TMConcept.Core.Music;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The mux's music (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>): looped when the track is shorter than the
/// video, ducked under the narration (each clip's spoken parts at its start; the whole clip when its format cannot be read), faded out at
/// the end.
/// </summary>
public sealed class MuxMusicMix(INarrationSilence silence, ILogger<MuxMusicMix> logger) : IMuxMusicMix
{
    /// <inheritdoc />
    public MuxMusic Of(PreparedMusic prepared, VideoMusic settings, IReadOnlyList<SpeechClip?> clips, RenderInput input)
    {
        ArgumentNullException.ThrowIfNull(prepared);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(clips);
        ArgumentNullException.ThrowIfNull(input);
        var spoken = clips.Select((c, i) => (Clip: c, Start: (long)Math.Round(input.Scenes[i].StartSeconds * 1000)))
            .Where(x => x.Clip is not null)
            .Select(x => (x.Start, SpokenOf(x.Clip!, x.Start)));
        var spans = MusicEnvelope.Merge(MusicEnvelope.Timeline(spoken));
        var (level, ducked, fade) = VideoStyleRules.MusicMix(settings);
        var length = input.DurationSeconds;
        if (prepared.Placement is not { } place)
        {
            return new MuxMusic(prepared.File, prepared.DurationMs < (long)Math.Round(length * 1000), length, MusicEnvelope.Expression(spans, level, ducked), fade);
        }

        // 0.1.45 (F8): the laid-out track (entry point, loop copies) when ffmpeg made it, under the scenes the plan chose.
        var file = place.BedFile ?? prepared.File;
        var playing = (place.EndSeconds ?? length) - place.StartSeconds;
        var seconds = place.BedFile is null ? prepared.DurationMs / 1000.0 : place.BedSeconds;
        return new MuxMusic(file, seconds + 0.001 < playing, length, MusicEnvelope.Expression(spans, level, ducked), place.EndSeconds is null ? fade : place.EndFadeSeconds,
            place.StartSeconds, place.EndSeconds, place.FadeInSeconds);
    }

    /// <summary>The spoken parts of a clip; the whole clip when its file cannot be read as a WAV this reads (the music ducks under all of it).</summary>
    private IReadOnlyList<NarrationSpan> SpokenOf(SpeechClip clip, long startMs)
    {
        try
        {
            return silence.Spoken(clip.File) ?? [new NarrationSpan(0, clip.DurationMs)];
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException)
        {
            // 0.1.77 log sweep: no silent catch. The music ducks under the whole clip instead of its spoken parts.
            logger.LogWarning(ex, "The narration clip at {Start} ms could not be read for its pauses; the music ducks under all of it", startMs);
            return [new NarrationSpan(0, clip.DurationMs)];
        }
    }
}
