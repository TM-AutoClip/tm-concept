using System.Globalization;
using System.Text;
using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>
/// Background music (0.1.44): one more input of the narration's mix with its own level envelope (<see cref="Chain"/>); alone (no narration) it
/// is the video's sound by itself.
/// </summary>
public sealed class MusicBedPart : IMuxFilterPart
{
    /// <inheritdoc />
    public int Order => 500;

    /// <inheritdoc />
    public void Add(MuxRequest request, FfmpegFilterGraph graph)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(graph);
        if (request.Music is not { } music)
        {
            return;
        }

        // A track shorter than the video plays again from its start (an input loop, no length to know in samples); it is cut at the video's
        // end by its chain either way.
        var input = graph.AddInput(music.Loop ? ["-stream_loop", "-1"] : [], music.File);
        graph.AddAudio(new FfmpegAudioStream(string.Create(CultureInfo.InvariantCulture, $"[{input}:a]") + Chain(music), "music", AlwaysMixed: false));
    }

    /// <summary>
    /// The music's filters (0.1.44, C3): 48 kHz stereo, cut at the video's length (a looped track too), the level envelope evaluated every
    /// frame (<see cref="MusicEnvelope.Expression"/>: ducked under the narration) and the fade-out at the end.
    /// </summary>
    public string Chain(MuxMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        var c = CultureInfo.InvariantCulture;
        var length = Math.Max(0.1, music.DurationSeconds);
        if (music.StartSeconds > 0 || music.EndSeconds is not null || music.FadeInSeconds > 0)
        {
            return WindowChain(music, length);
        }

        var chain = new StringBuilder(string.Create(c, $"aresample=48000,aformat=channel_layouts=stereo,atrim=duration={length:0.###},asetpts=PTS-STARTPTS"));
        chain.Append(",volume='").Append(music.Volume).Append("':eval=frame");
        var fade = Math.Min(Math.Max(0, music.FadeOutSeconds), length);
        if (fade > 0)
        {
            chain.Append(c, $",afade=t=out:st={length - fade:0.###}:d={fade:0.###}");
        }

        return chain.ToString();
    }

    /// <summary>
    /// The music's filters when it plays under only some scenes or fades in (0.1.45, the scene plan's hints): cut to the part it plays, faded in
    /// at its start and out before its end (the video's end takes the template's fade-out), delayed to its start, then the level envelope
    /// (its <c>t</c> is the video's time after the delay).
    /// </summary>
    private static string WindowChain(MuxMusic music, double length)
    {
        var c = CultureInfo.InvariantCulture;
        var start = Math.Clamp(music.StartSeconds, 0, length - 0.1);
        var end = Math.Clamp(music.EndSeconds ?? length, start + 0.1, length);
        var playing = end - start;
        var chain = new StringBuilder(string.Create(c, $"aresample=48000,aformat=channel_layouts=stereo,atrim=duration={playing:0.###},asetpts=PTS-STARTPTS"));
        var fadeIn = Math.Min(Math.Max(0, music.FadeInSeconds), playing / 2);
        if (fadeIn > 0)
        {
            chain.Append(c, $",afade=t=in:st=0:d={fadeIn:0.###}");
        }

        var fadeOut = Math.Min(Math.Max(0, music.FadeOutSeconds), playing - fadeIn);
        if (fadeOut > 0)
        {
            chain.Append(c, $",afade=t=out:st={playing - fadeOut:0.###}:d={fadeOut:0.###}");
        }

        if (start > 0)
        {
            var delay = Math.Round(start * 1000).ToString("0", c);
            chain.Append(c, $",adelay=delays={delay}:all=1");
        }

        chain.Append(",volume='").Append(music.Volume).Append("':eval=frame");
        return chain.ToString();
    }
}
