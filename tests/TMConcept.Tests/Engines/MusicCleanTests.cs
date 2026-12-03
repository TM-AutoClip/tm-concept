using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Music;
using TMConcept.Engines.Media;
using TMConcept.Tests.Fakes;
using static TMConcept.Tests.MusicFixtureAudio;

namespace TMConcept.Tests.Engines;

/// <summary>
/// "Sesi temizle" with ffmpeg (music 5, 3 Dec 2026; review of music 5: its real paths had no test). The sound files around a cleaner are any
/// piece read as a float WAV and a 24-bit FLAC written at the piece's own rate; ffmpeg's FFT denoiser (<see cref="FfmpegHissCleaner"/>) run by
/// the real ffmpeg (TMCONCEPT_TEST_FFMPEG or PATH; skipped without one) on a fixture lowers the hiss where the music stops and keeps the music.
/// </summary>
public sealed class MusicCleanTests
{
    private const int Rate = 44_100;

    [Fact]
    public void ThePieceIsReadAsAFloatWavAndTheCopyWrittenAs24BitFlac()
    {
        FfmpegCleanFiles.DecodeArguments("piece.mp3", "source.wav")
            .ShouldBe(["-hide_banner", "-loglevel", "error", "-y", "-i", "piece.mp3", "-vn", "-map_metadata", "-1", "-c:a", "pcm_f32le", "source.wav"],
                "any format Müziklerim holds, its rate and channels kept, nothing rounded");

        var encode = FfmpegCleanFiles.FlacArguments("cleaned.wav", null, "cleaned.flac");
        encode.ShouldBe(["-hide_banner", "-loglevel", "error", "-y", "-i", "cleaned.wav", "-vn", "-map_metadata", "-1", "-c:a", "flac", "-sample_fmt", "s32", "cleaned.flac"]);
        encode.ShouldNotContain("-af", "the cleaned samples are written as they are");
        encode.ShouldNotContain("-ar", "the piece keeps its rate");

        var filtered = FfmpegCleanFiles.FlacArguments("piece.flac", FfmpegHissCleaner.Filter, "cleaned.flac").ToList();
        filtered[filtered.IndexOf("-af") + 1].ShouldBe("afftdn=nr=12:nf=-50:nt=w", "ffmpeg's defaults written out: a later ffmpeg cleans the same");
        filtered.TakeLast(5).ShouldBe(["-c:a", "flac", "-sample_fmt", "s32", "cleaned.flac"]);
    }

    [Fact]
    public async Task AFailedCleaningRunIsANamedCleaningFailure()
    {
        var files = new FfmpegCleanFiles(new MusicFfmpeg(new ScriptedFfmpeg(() => new FfmpegResult(1, "Invalid argument", false)), NullLogger<MusicFfmpeg>.Instance));
        var folder = Path.Combine(TestFolders.Root, "clean-fail-" + Guid.NewGuid().ToString("N"));
        try
        {
            var error = await Should.ThrowAsync<MusicGenerationException>(() => files.FilterAsync("piece.wav", FfmpegHissCleaner.Filter,
                Path.Combine(folder, "cleaned.flac"), TestContext.Current.CancellationToken));
            error.Code.ShouldBe(MusicFailure.Cleaning);
            error.Message.ShouldBe("The piece could not be cleaned (ffmpeg 1).");
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// A chord for 4 s and then 2 s where only a steady hiss plays (white, about −55 dBFS, the level the developer's AudioLDM 2 pieces had
    /// under their music). Measured by hand before this test (ffmpeg 9.0.2): the hiss went from −55.0 to −67.0 dBFS, the music's RMS changed
    /// by less than 0.001 dB.
    /// </summary>
    [Fact]
    public async Task ARealFfmpegLowersTheHissWhereTheMusicStopsAndKeepsTheMusic()
    {
        var ffmpeg = PlaybackTests.Ffmpeg();
        if (ffmpeg is null)
        {
            Assert.Skip("ffmpeg was not found (PATH or TMCONCEPT_TEST_FFMPEG).");
        }

        var folder = Path.Combine(TestFolders.Root, "clean-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var piece = Path.Combine(folder, "piece.wav");
            WriteFloatWave(piece, Hissy(), Rate);
            var original = await File.ReadAllBytesAsync(piece, TestContext.Current.CancellationToken);
            var cleaner = new FfmpegHissCleaner(new FfmpegCleanFiles(Ffmpeg(ffmpeg)), new InstalledFfmpegTools(ffmpeg), NullLogger<FfmpegHissCleaner>.Instance);
            cleaner.Ready.ShouldBeTrue("ffmpeg is all it needs");
            var work = Path.Combine(folder, "work");
            var output = Path.Combine(work, MusicGenerationRules.CleanedName);

            await cleaner.CleanAsync(piece, output, work, TestContext.Current.CancellationToken);

            var before = await DecodeAsync(ffmpeg, piece, folder);
            var after = await DecodeAsync(ffmpeg, output, folder);
            var hissBefore = Db(Rms(before, Rate, 4.2, 5.8));
            var hissAfter = Db(Rms(after, Rate, 4.2, 5.8));
            hissBefore.ShouldBe(-55, 1, "the fixture's hiss");
            hissAfter.ShouldBeLessThan(hissBefore - 8, "the hiss where the music stops is lowered");
            Db(Rms(after, Rate, 0.5, 3.5)).ShouldBe(Db(Rms(before, Rate, 0.5, 3.5)), 0.5, "the music is kept");
            var stream = await RunAsync(ffmpeg, ["-hide_banner", "-i", output], allowFailure: true);
            stream.ShouldContain("flac, 44100 Hz", Case.Sensitive, "at the piece's own rate");
            stream.ShouldContain("(24 bit)");
            (await File.ReadAllBytesAsync(piece, TestContext.Current.CancellationToken)).ShouldBe(original, "the piece itself is never touched");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Six seconds at 44.1 kHz: a three-note chord for 4 s, a steady white hiss (about −55 dBFS, a fixed seed) all through.</summary>
    private static float[] Hissy()
    {
        var random = new Random(7);
        var samples = new float[Rate * 6];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = (double)i / Rate;
            var music = t < 4 ? 0.25 * (Math.Sin(2 * Math.PI * 220 * t) + (0.5 * Math.Sin((2 * Math.PI * 330 * t) + 1)) + (0.33 * Math.Sin((2 * Math.PI * 440 * t) + 2))) : 0;
            var hiss = 0.00308 * ((2 * random.NextDouble()) - 1);
            samples[i] = (float)(music + hiss);
        }

        return samples;
    }
}
