using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Music;

namespace TMConcept.Engines.Media;

/// <summary>
/// <see cref="IMusicLevel"/> with the app's ffmpeg (music 5, 3 Dec 2026): first ffmpeg's EBU R128 meter (<c>loudnorm</c> in its measuring
/// pass, <c>print_format=json</c>: the integrated loudness and the 4× oversampled true peak), then one run that applies the gain
/// (<see cref="IMusicGain"/>) as a plain <c>volume</c>, resamples once to 48 kHz with the steeper filter
/// (<see cref="MusicGenerationRules.ResamplerOptions"/>) and writes 24-bit FLAC. loudnorm is only the meter here: its own normaliser would
/// compress the music (its dynamic mode) and upsample it to 192 kHz. Measured on a fixture (music 5): a quiet float piece levelled this way
/// keeps its music-to-noise ratio to 0.1 dB, has no sample at full scale and stays under the ceiling; the old DiffRhythm chain had put its
/// peak at +0.01 dBTP and its noise 18 dB higher.
/// </summary>
public sealed class FfmpegMusicLevel(IMusicFfmpeg ffmpeg, IMusicGain gain, ILogger<FfmpegMusicLevel> logger) : IMusicLevel
{
    private const string Failure = "The made piece could not be levelled";

    /// <summary>The ffmpeg arguments that measure <paramref name="file"/> (pure; the JSON block is written at the info level).</summary>
    public static IReadOnlyList<string> MeasureArguments(string file) =>
        ["-hide_banner", "-nostats", "-loglevel", "info", "-i", file, "-vn", "-af", "loudnorm=print_format=json", "-f", "null", "-"];

    /// <summary>The ffmpeg arguments that write <paramref name="file"/> with <paramref name="gainDb"/> into <paramref name="output"/> (pure).</summary>
    public static IReadOnlyList<string> ApplyArguments(string file, double gainDb, string output)
    {
        var c = CultureInfo.InvariantCulture;
        return
        [
            "-hide_banner", "-loglevel", "error", "-y", "-i", file, "-vn", "-map_metadata", "-1",
            "-af", string.Create(c, $"volume={gainDb:0.00}dB,aresample={MusicGenerationRules.LevelSampleRate}:{MusicGenerationRules.ResamplerOptions}"),
            "-c:a", "flac", "-sample_fmt", "s32", output,
        ];
    }

    /// <summary>
    /// The loudness in ffmpeg's measuring output (<paramref name="lines"/>): the last JSON block's <c>input_i</c> and <c>input_tp</c>
    /// ("-inf" for silence); null when there is no readable block.
    /// </summary>
    public static MusicLoudness? Read(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var start = -1;
        var end = -1;
        for (var i = lines.Count - 1; i >= 0; i--)
        {
            var line = lines[i].Trim();
            if (end < 0 && line == "}")
            {
                end = i;
            }
            else if (end >= 0 && line == "{")
            {
                start = i;
                break;
            }
        }

        if (start < 0)
        {
            return null;
        }

        var text = new StringBuilder();
        for (var i = start; i <= end; i++)
        {
            text.AppendLine(lines[i]);
        }

        try
        {
            using var json = JsonDocument.Parse(text.ToString());
            return json.RootElement.TryGetProperty("input_i", out var integrated) && json.RootElement.TryGetProperty("input_tp", out var peak)
                && Number(integrated.GetString()) is { } lufs && Number(peak.GetString()) is { } dbtp
                ? new MusicLoudness(lufs, dbtp)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<GeneratedMusic> LevelAsync(GeneratedMusic music, string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(music);
        Directory.CreateDirectory(folder);
        var output = Path.Combine(folder, MusicGenerationRules.LevelledName);
        if (string.Equals(Path.GetFullPath(music.File), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase))
        {
            throw new MusicGenerationException("The made piece already has the levelled piece's name.") { Code = MusicFailure.Music };
        }

        var lines = new List<string>();

        // The runner reads ffmpeg's two streams on their own threads: the lines are added under a lock.
        var measured = await ffmpeg.RunAsync(MeasureArguments(music.File), folder, null, line =>
        {
            lock (lines)
            {
                lines.Add(line);
            }
        }, "measure the made piece", Failure, MusicFailure.Music, cancellationToken).ConfigureAwait(false);
        var loudness = Read(lines);
        if (loudness is null)
        {
            logger.LogWarning("Music level: ffmpeg wrote no loudness for the made piece: {Lines}", measured.Error((folder, "<work>")));
            throw new MusicGenerationException("The made piece's loudness could not be measured.") { Code = MusicFailure.Music };
        }

        var db = gain.GainDb(loudness);
        if (File.Exists(output))
        {
            File.Delete(output);
        }

        await ffmpeg.RunAsync(ApplyArguments(music.File, db, output), folder, output, null, "level the made piece", Failure, MusicFailure.Music, cancellationToken)
            .ConfigureAwait(false);
        logger.LogInformation("Music level: {Lufs:0.0} LUFS, true peak {Peak:0.0} dBTP; gain {Gain:+0.0;-0.0;0.0} dB (target {Target} LUFS, ceiling {Ceiling} dBTP, "
            + "lift at most {Lift} dB), {Rate} Hz 24-bit FLAC", loudness.IntegratedLufs, loudness.TruePeakDbtp, db, MusicGenerationRules.LevelLufs,
            MusicGenerationRules.LevelCeilingDbtp, MusicGenerationRules.LevelMaxLiftDb, MusicGenerationRules.LevelSampleRate);
        return music with { File = output };
    }

    /// <summary>ffmpeg's number ("-20.31", "-inf", "inf"); null when it is none.</summary>
    private static double? Number(string? text)
    {
        var value = (text ?? string.Empty).Trim();
        if (value.Equals("-inf", StringComparison.OrdinalIgnoreCase))
        {
            return double.NegativeInfinity;
        }

        if (value.Equals("inf", StringComparison.OrdinalIgnoreCase) || value.Equals("+inf", StringComparison.OrdinalIgnoreCase))
        {
            return double.PositiveInfinity;
        }

        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
    }
}
