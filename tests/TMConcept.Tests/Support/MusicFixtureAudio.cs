using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Engines.Media;
using TMConcept.Engines.Processes;
using TMConcept.Tests.Engines;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests;

/// <summary>
/// Sound fixtures and the real ffmpeg of the music tests (music 5: the level, the join, the cleaners): float WAV files written here, the app's
/// music ffmpeg step over the test's ffmpeg (TMCONCEPT_TEST_FFMPEG or PATH, <see cref="PlaybackTests.Ffmpeg"/>; the tests skip without one), and
/// ffmpeg's output decoded back to samples for measuring.
/// </summary>
internal static class MusicFixtureAudio
{
    /// <summary>Writes <paramref name="samples"/> (interleaved when <paramref name="channels"/> is more than one) as a 32-bit float WAV.</summary>
    public static void WriteFloatWave(string path, float[] samples, int rate, short channels = 1)
    {
        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream);
        var bytes = samples.Length * sizeof(float);
        writer.Write("RIFF"u8);
        writer.Write(36 + bytes);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)3);
        writer.Write(channels);
        writer.Write(rate);
        writer.Write(rate * channels * sizeof(float));
        writer.Write((short)(channels * sizeof(float)));
        writer.Write((short)32);
        writer.Write("data"u8);
        writer.Write(bytes);
        writer.Write(MemoryMarshal.AsBytes(samples.AsSpan()));
    }

    /// <summary>The app's music ffmpeg step (<see cref="IMusicFfmpeg"/>) running the real <paramref name="ffmpeg"/>.</summary>
    public static IMusicFfmpeg Ffmpeg(string ffmpeg) =>
        new MusicFfmpeg(new FfmpegRunner(new InstalledFfmpegTools(ffmpeg), new ProcessRunner(ChildProcessTests.Guard(), NullLogger<ProcessRunner>.Instance,
            TimeProvider.System), NullLogger<FfmpegRunner>.Instance), NullLogger<MusicFfmpeg>.Instance);

    /// <summary>Runs <paramref name="ffmpeg"/> and returns what it wrote to its error stream (its log); a failure fails the test unless allowed.</summary>
    public static async Task<string> RunAsync(string ffmpeg, IReadOnlyList<string> arguments, bool allowFailure, string? folder = null)
    {
        var info = new ProcessStartInfo(ffmpeg) { RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = folder ?? string.Empty };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var error = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        if (!allowFailure)
        {
            process.ExitCode.ShouldBe(0, error);
        }

        return error;
    }

    /// <summary>
    /// The samples of <paramref name="file"/> as 32-bit floats, shaped by <paramref name="shape"/> (ffmpeg's output options, for example
    /// <c>-ac 1 -ar 48000</c> or a <c>pan</c> filter that takes one channel).
    /// </summary>
    public static async Task<float[]> DecodeAsync(string ffmpeg, string file, string folder, params string[] shape)
    {
        var raw = Path.Combine(folder, "decoded-" + Guid.NewGuid().ToString("N") + ".f32");
        await RunAsync(ffmpeg, ["-hide_banner", "-loglevel", "error", "-y", "-i", file, .. shape, "-f", "f32le", raw], allowFailure: false, folder);
        var bytes = await File.ReadAllBytesAsync(raw, TestContext.Current.CancellationToken);
        return MemoryMarshal.Cast<byte, float>(bytes).ToArray();
    }

    /// <summary>The RMS of mono <paramref name="samples"/> at <paramref name="rate"/> from <paramref name="from"/> to <paramref name="to"/> seconds.</summary>
    public static double Rms(float[] samples, int rate, double from, double to)
    {
        var start = (int)(from * rate);
        var end = Math.Min(samples.Length, (int)(to * rate));
        var sum = 0.0;
        for (var i = start; i < end; i++)
        {
            sum += samples[i] * (double)samples[i];
        }

        return Math.Sqrt(sum / Math.Max(1, end - start));
    }

    /// <summary><paramref name="value"/> in decibels (silence as −240 dB).</summary>
    public static double Db(double value) => 20 * Math.Log10(Math.Max(value, 1e-12));

    /// <summary>
    /// The longest run of neighbouring samples at the largest magnitude (within a ten-thousandth of it): a clipped piece has runs of tens of
    /// samples there (a 220 Hz tone clipped a third under its peak: about 58 at 48 kHz), an unclipped one one or two.
    /// </summary>
    public static int LongestFlatRun(float[] samples)
    {
        var peak = samples.Length == 0 ? 0 : samples.Max(s => Math.Abs(s));
        var longest = 0;
        var run = 0;
        foreach (var sample in samples)
        {
            run = Math.Abs(Math.Abs(sample) - peak) <= peak * 1e-4 ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return longest;
    }
}
