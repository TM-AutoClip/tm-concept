using System.Globalization;
using System.Text;
using TMConcept.Core.Music;

namespace TMConcept.Engines.Media;

/// <summary>
/// The pieces of one length joined with the app's ffmpeg (music 1, <see cref="IMusicJoiner"/>): every piece at 48 kHz stereo (a model's mono
/// or 16 kHz piece is made alike; music 5: with the steeper resampler, <see cref="MusicGenerationRules.ResamplerOptions"/>), each joined to
/// the next with a triangular <c>acrossfade</c> (as the bed's loop copies), cut at the asked length with a short fade at its end, written as
/// a 32-bit float WAV (<see cref="MusicPieceSet.JoinedName"/>): the joined piece is only an intermediate, the 24-bit FLAC is written by the
/// level step alone (<see cref="IMusicLevel"/>). Review of music 5: the scripts write the pieces as the model made them (float, no gain, no
/// clipping), so a piece may go over full scale; an integer file (the FLAC <c>s32</c> it was) hard-clips there before the level can turn
/// it down. Measured with the real ffmpeg 9.0.2 on two float pieces at +3.5 dBFS through this graph: as FLAC flat factor 25.9 and 78,918
/// samples at the clip level; as float WAV flat factor 0, the peaks kept.
/// </summary>
public sealed class FfmpegMusicJoiner(IMusicFfmpeg ffmpeg) : IMusicJoiner
{
    /// <summary>The ffmpeg arguments that join <paramref name="files"/> into <paramref name="output"/> (pure; tests read them).</summary>
    public static IReadOnlyList<string> Arguments(IReadOnlyList<string> files, double crossfadeSeconds, int seconds, double endFadeSeconds, string output)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count < 2)
        {
            throw new ArgumentException("Joining needs at least two pieces.", nameof(files));
        }

        var c = CultureInfo.InvariantCulture;
        var arguments = new List<string> { "-hide_banner", "-loglevel", "error", "-y" };
        var filter = new StringBuilder();
        for (var i = 0; i < files.Count; i++)
        {
            arguments.Add("-i");
            arguments.Add(files[i]);
            filter.Append(c, $"[{i}:a]aresample={MusicGenerationRules.LevelSampleRate}:{MusicGenerationRules.ResamplerOptions},")
                .Append(c, $"aformat=sample_fmts=fltp:channel_layouts=stereo[p{i}];");
        }

        var previous = "p0";
        for (var i = 1; i < files.Count; i++)
        {
            var next = "j" + i.ToString(c);
            filter.Append(c, $"[{previous}][p{i}]acrossfade=d={crossfadeSeconds:0.###}:c1=tri:c2=tri[{next}];");
            previous = next;
        }

        var fade = Math.Min(endFadeSeconds, seconds / 4.0);
        filter.Append(c, $"[{previous}]atrim=duration={seconds},afade=t=out:st={seconds - fade:0.###}:d={fade:0.###}[out]");
        arguments.AddRange(["-filter_complex", filter.ToString(), "-map", "[out]", "-c:a", "pcm_f32le", output]);
        return arguments;
    }

    /// <inheritdoc />
    public async Task JoinAsync(IReadOnlyList<string> files, double crossfadeSeconds, int seconds, string output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(files);
        var folder = Path.GetDirectoryName(Path.GetFullPath(output))!;
        Directory.CreateDirectory(folder);
        await ffmpeg.RunAsync(Arguments(files, crossfadeSeconds, seconds, MusicGenerationRules.EndFadeSeconds, output), folder, output, null,
            $"join the {files.Count} music pieces", $"The {files.Count} music pieces could not be joined", MusicFailure.Music, cancellationToken).ConfigureAwait(false);
    }
}
