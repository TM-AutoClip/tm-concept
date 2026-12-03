using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Music;
using TMConcept.Core.Tools;
using TMConcept.Engines.Media;
using TMConcept.Tests.Fakes;
using static TMConcept.Tests.MusicFixtureAudio;

namespace TMConcept.Tests.Engines;

/// <summary>
/// Music 5 (3 Dec 2026, the developer heard hiss and crackle: "kısık üretilip yükseltiliyor"): every made piece is levelled once — its loudness
/// and true peak measured by ffmpeg's EBU R128 meter, one linear gain to −18 LUFS that never takes the true peak over −1 dBTP and lifts at most
/// 12 dB, one resampling to 48 kHz, 24-bit FLAC. The real-ffmpeg tests (TMCONCEPT_TEST_FFMPEG or PATH; skipped without one) level fixtures made
/// here: the noise under the music is not raised against it, nothing reaches full scale; and (review of music 5) pieces over full scale are
/// joined as float, so nothing is clipped before the level turns them down.
/// </summary>
public sealed class MusicLevelTests
{
    private const int Rate = 44_100;

    /// <summary>The joined pieces' rate: the joiner's own, so it does not resample them and a clipped run would stay flat.</summary>
    private const int JoinRate = MusicGenerationRules.LevelSampleRate;

    [Theory]
    [InlineData(-22, -6, 4)]
    [InlineData(-14, -0.5, -4)]
    [InlineData(-20, -1.5, 0.5)]
    [InlineData(-40, -25, 12)]
    [InlineData(-18, -9, 0)]
    public void TheGainReachesTheTargetUnderTheCeilingAndLiftsAtMostTwelveDb(double lufs, double peak, double gain)
    {
        new MusicGain().GainDb(new MusicLoudness(lufs, peak)).ShouldBe(gain, 1e-9);
    }

    [Fact]
    public void SilenceIsLeftAsItIs()
    {
        new MusicGain().GainDb(new MusicLoudness(double.NegativeInfinity, double.NegativeInfinity)).ShouldBe(0, "lifting silence lifts only noise");
        new MusicGain().GainDb(new MusicLoudness(-30, double.NegativeInfinity)).ShouldBe(12, "no peak read: the lift limit still holds");
    }

    [Fact]
    public void FfmpegsMeasureIsReadFromItsLastJsonBlock()
    {
        string[] lines =
        [
            "Input #0, wav, from 'piece.wav':",
            "[Parsed_loudnorm_0 @ 000001] ",
            "{",
            "\t\"input_i\" : \"-20.31\",",
            "\t\"input_tp\" : \"-5.98\",",
            "\t\"input_lra\" : \"3.40\",",
            "\t\"input_thresh\" : \"-30.52\",",
            "\t\"target_offset\" : \"0.00\"",
            "}",
        ];
        FfmpegMusicLevel.Read(lines).ShouldBe(new MusicLoudness(-20.31, -5.98));

        FfmpegMusicLevel.Read(["{", "\"input_i\" : \"-inf\",", "\"input_tp\" : \"-inf\"", "}"])
            .ShouldBe(new MusicLoudness(double.NegativeInfinity, double.NegativeInfinity), "a silent piece");
        FfmpegMusicLevel.Read(["Stream #0:0: Audio: pcm_f32le"]).ShouldBeNull("no block: not measured");
        FfmpegMusicLevel.Read(["{", "\"input_i\" : \"-20\",", "}"]).ShouldBeNull("a broken block is not a measurement");
        FfmpegMusicLevel.Read(["{", "\"input_i\" : \"x\",", "\"input_tp\" : \"-1\"", "}"]).ShouldBeNull("a number ffmpeg never writes");
    }

    [Fact]
    public void TheLevelIsOnePlainGainOneResamplingAnd24Bits()
    {
        var measure = FfmpegMusicLevel.MeasureArguments("piece.wav");
        measure.ShouldContain("loudnorm=print_format=json");
        measure.TakeLast(3).ShouldBe(["-f", "null", "-"], "the measure writes nothing");

        var apply = FfmpegMusicLevel.ApplyArguments("piece.wav", 4.125, "levelled.flac");
        var filter = apply[apply.ToList().IndexOf("-af") + 1];
        filter.ShouldBe("volume=4.13dB,aresample=48000:" + MusicGenerationRules.ResamplerOptions);
        filter.ShouldNotContain("loudnorm", Case.Sensitive, "loudnorm only measures: its normaliser would compress the music and upsample it to 192 kHz");
        filter.ShouldNotContain("limiter");
        apply.TakeLast(5).ShouldBe(["-c:a", "flac", "-sample_fmt", "s32", "levelled.flac"], "24-bit FLAC: no rounding to 16 bits before the video");
        FfmpegMusicLevel.ApplyArguments("piece.wav", -1.5, "o.flac").ShouldContain("volume=-1.50dB,aresample=48000:" + MusicGenerationRules.ResamplerOptions);
    }

    [Fact]
    public void TheJoinerResamplesWithTheSameFilterAndWritesFloat()
    {
        var arguments = FfmpegMusicJoiner.Arguments(["a.wav", "b.wav"], 2, 60, 1, MusicPieceSet.JoinedName);
        var filter = arguments[arguments.ToList().IndexOf("-filter_complex") + 1];
        filter.ShouldContain("[0:a]aresample=48000:" + MusicGenerationRules.ResamplerOptions + ",aformat=sample_fmts=fltp:channel_layouts=stereo[p0]");
        arguments.TakeLast(3).ShouldBe(["-c:a", "pcm_f32le", "joined.wav"], "review of music 5: an integer file clipped what went over full scale");
        arguments.ShouldNotContain("flac", "only the level step writes the FLAC");
    }

    [Fact]
    public async Task AMissingOrFailingFfmpegIsANamedFailureOfTheStep()
    {
        var missing = new MusicFfmpeg(new ScriptedFfmpeg(() => throw new ToolInstallException("ffmpeg is not installed.") { Code = "missing" }),
            NullLogger<MusicFfmpeg>.Instance);
        var error = await Should.ThrowAsync<MusicGenerationException>(() => missing.RunAsync(["-i", "a"], ".", null, null, "level the made piece",
            "The made piece could not be levelled", MusicFailure.Music, CancellationToken.None));
        error.Message.ShouldBe("The made piece could not be levelled: ffmpeg is not installed.");
        error.Code.ShouldBe(MusicFailure.Music);

        var failing = new MusicFfmpeg(new ScriptedFfmpeg(() => new FfmpegResult(1, "Invalid argument", false)), NullLogger<MusicFfmpeg>.Instance);
        error = await Should.ThrowAsync<MusicGenerationException>(() => failing.RunAsync(["-i", "a"], ".", "o.flac", null, "clean a piece",
            "The piece could not be cleaned", MusicFailure.Cleaning, CancellationToken.None));
        error.Message.ShouldBe("The piece could not be cleaned (ffmpeg 1).");
        error.Code.ShouldBe(MusicFailure.Cleaning);

        var level = new FfmpegMusicLevel(new MusicFfmpeg(new ScriptedFfmpeg(() => new FfmpegResult(0, string.Empty, true)), NullLogger<MusicFfmpeg>.Instance),
            new MusicGain(), NullLogger<FfmpegMusicLevel>.Instance);
        (await Should.ThrowAsync<MusicGenerationException>(() => level.LevelAsync(new GeneratedMusic("piece.wav", 0, true), TestFolders.Root,
            CancellationToken.None))).Message.ShouldBe("The made piece's loudness could not be measured.", "no meter output: never a silent pass");
    }

    /// <summary>
    /// A quiet piece (a chord at about −35 LUFS, its noise at about −95 dBFS, a gap where only the noise plays) is lifted by the largest lift
    /// only; a louder one reaches −18 LUFS. Either way the noise keeps its distance from the music (the old DiffRhythm chain lifted the
    /// noise by 18 dB with a peak at full scale), the true peak stays under −1 dBTP, and the file is 48 kHz 24-bit FLAC.
    /// </summary>
    [Theory]
    [InlineData(0.02, 12)]
    [InlineData(0.25, double.NaN)]
    public async Task ARealFfmpegLevelsAPieceWithoutRaisingItsNoiseAgainstTheMusic(double amplitude, double expectedGain)
    {
        var ffmpeg = PlaybackTests.Ffmpeg();
        if (ffmpeg is null)
        {
            Assert.Skip("ffmpeg was not found (PATH or TMCONCEPT_TEST_FFMPEG).");
        }

        var folder = Path.Combine(TestFolders.Root, "level-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var piece = Path.Combine(folder, "piece.wav");
            WriteFloatWave(piece, Fixture(amplitude), Rate);
            var level = new FfmpegMusicLevel(Ffmpeg(ffmpeg), new MusicGain(), NullLogger<FfmpegMusicLevel>.Instance);

            var before = await MeasureAsync(ffmpeg, piece, folder);
            var made = await level.LevelAsync(new GeneratedMusic(piece, 0.04m, true), folder, TestContext.Current.CancellationToken);

            made.ShouldBe(new GeneratedMusic(Path.Combine(folder, MusicGenerationRules.LevelledName), 0.04m, true), "the same piece and price, levelled");
            var after = await MeasureAsync(ffmpeg, made.File, folder);
            var gain = after.IntegratedLufs - before.IntegratedLufs;
            if (double.IsNaN(expectedGain))
            {
                after.IntegratedLufs.ShouldBe(MusicGenerationRules.LevelLufs, 0.6, "a piece that needs a small lift reaches the target");
            }
            else
            {
                gain.ShouldBe(expectedGain, 0.6, "a quiet piece is lifted by the largest lift only");
            }

            after.TruePeakDbtp.ShouldBeLessThanOrEqualTo(MusicGenerationRules.LevelCeilingDbtp + 0.1);
            var original = await DecodeAsync(ffmpeg, piece, folder, "-ac", "1", "-ar", "48000");
            var levelled = await DecodeAsync(ffmpeg, made.File, folder, "-ac", "1", "-ar", "48000");
            var distanceBefore = Db(Rms(original, 48000, 0.5, 3.5)) - Db(Rms(original, 48000, 4.2, 5.8));
            var distanceAfter = Db(Rms(levelled, 48000, 0.5, 3.5)) - Db(Rms(levelled, 48000, 4.2, 5.8));
            distanceAfter.ShouldBe(distanceBefore, 0.5, "the noise floor is not raised against the music: the level adds no noise");
            levelled.Max(v => Math.Abs(v)).ShouldBeLessThan(0.95f, "nothing near full scale");

            var stream = await RunAsync(ffmpeg, ["-hide_banner", "-i", made.File], allowFailure: true);
            stream.ShouldContain("flac, 48000 Hz");
            stream.ShouldContain("(24 bit)");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Review of music 5: the scripts write a piece as the model made it (float, no gain, no clipping), so it may go over full scale. Two stereo
    /// tones peaking at 1.5 (+3.5 dBFS) are joined by the real ffmpeg and then levelled: the joined piece keeps the peaks (nothing is clipped
    /// before the level), the levelled piece has no flat (clipped) run and its true peak stays under −1 dBTP. Measured on the same graph with
    /// the FLAC <c>s32</c> intermediate the joiner had: flat factor 25.9, 78,918 samples at the clip level.
    /// </summary>
    [Fact]
    public async Task ARealFfmpegJoinsPiecesOverFullScaleWithoutClippingThemBeforeTheLevel()
    {
        var ffmpeg = PlaybackTests.Ffmpeg();
        if (ffmpeg is null)
        {
            Assert.Skip("ffmpeg was not found (PATH or TMCONCEPT_TEST_FFMPEG).");
        }

        var folder = Path.Combine(TestFolders.Root, "join-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var first = Path.Combine(folder, "a.wav");
            var second = Path.Combine(folder, "b.wav");
            WriteFloatWave(first, Tone(220, 1.5), JoinRate, channels: 2);
            WriteFloatWave(second, Tone(330, 1.5), JoinRate, channels: 2);
            var music = Ffmpeg(ffmpeg);
            var joined = Path.Combine(folder, MusicPieceSet.JoinedName);

            await new FfmpegMusicJoiner(music).JoinAsync([first, second], MusicGenerationRules.CrossfadeSeconds, 10, joined, TestContext.Current.CancellationToken);

            var kept = await DecodeAsync(ffmpeg, joined, folder, "-af", "pan=mono|c0=c0");
            kept.Max(v => Math.Abs(v)).ShouldBeGreaterThan(1.4f, "the joined piece keeps what is over full scale until the level turns it down");
            LongestFlatRun(kept).ShouldBeLessThan(4, "nothing clipped in the join");

            var made = await new FfmpegMusicLevel(music, new MusicGain(), NullLogger<FfmpegMusicLevel>.Instance)
                .LevelAsync(new GeneratedMusic(joined, 0, true), folder, TestContext.Current.CancellationToken);
            var levelled = await DecodeAsync(ffmpeg, made.File, folder, "-af", "pan=mono|c0=c0");
            LongestFlatRun(levelled).ShouldBeLessThan(4, "no clipped run in the levelled piece");
            (await MeasureAsync(ffmpeg, made.File, folder)).TruePeakDbtp.ShouldBeLessThanOrEqualTo(MusicGenerationRules.LevelCeilingDbtp + 0.1);
            (await RunAsync(ffmpeg, ["-hide_banner", "-i", made.File], allowFailure: true)).ShouldContain("(24 bit)", Case.Sensitive, "the level writes the FLAC");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Six seconds of a stereo tone at <paramref name="frequency"/> peaking at <paramref name="peak"/> (both channels alike).</summary>
    private static float[] Tone(double frequency, double peak)
    {
        var samples = new float[JoinRate * 6 * 2];
        for (var i = 0; i < samples.Length / 2; i++)
        {
            var value = (float)(peak * Math.Sin(2 * Math.PI * frequency * i / JoinRate));
            samples[2 * i] = value;
            samples[(2 * i) + 1] = value;
        }

        return samples;
    }

    /// <summary>
    /// Six seconds at 44.1 kHz: a chord with a slow swell and short hits for 4 s at <paramref name="amplitude"/>, then 2 s of only its noise
    /// (white, about −95 dBFS, a fixed seed).
    /// </summary>
    private static float[] Fixture(double amplitude)
    {
        var random = new Random(5);
        var samples = new float[Rate * 6];
        double[] notes = [110, 220, 277.2, 329.6, 440, 659.3];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = (double)i / Rate;
            var music = 0.0;
            if (t < 4)
            {
                for (var n = 0; n < notes.Length; n++)
                {
                    music += Math.Sin(2 * Math.PI * notes[n] * t + n) / (n + 1);
                }

                var hit = t % 0.5;
                music = (music / 2.5 * (0.6 + 0.4 * Math.Sin(2 * Math.PI * t / 4))) + (hit < 0.08 ? Math.Exp(-hit / 0.012) * Math.Sin(2 * Math.PI * 90 * hit) : 0);
            }

            var noise = (random.NextDouble() + random.NextDouble() + random.NextDouble() - 1.5) * 3.5e-5;
            samples[i] = (float)((music * amplitude) + noise);
        }

        return samples;
    }

    private static async Task<MusicLoudness> MeasureAsync(string ffmpeg, string file, string folder)
    {
        var output = await RunAsync(ffmpeg, FfmpegMusicLevel.MeasureArguments(file), allowFailure: false, folder);
        return FfmpegMusicLevel.Read(output.Split('\n')).ShouldNotBeNull(output);
    }
}
