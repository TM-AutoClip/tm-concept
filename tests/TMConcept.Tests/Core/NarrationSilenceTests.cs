using Shouldly;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Tests.Core;

/// <summary>
/// No dead air (0.1.24): a voice's silences before, inside and after its words are cut to short natural pauses, so a video made of the
/// trimmed clips has no gap above <see cref="NarrationGaps.MaxPauseMs"/> anywhere on its timeline. 0.1.62: at most 0.25 s, and every cut fades.
/// </summary>
public sealed class NarrationSilenceTests : IDisposable
{
    private const int Rate = 24_000;
    private readonly string _folder = Path.Combine(TestFolders.Root, "tmc-silence-" + Guid.NewGuid().ToString("N"));

    public NarrationSilenceTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>A clip of tone and silence: positive = that many ms of a 220 Hz tone, negative = that many ms of silence.</summary>
    private string Clip(string name, params int[] parts)
    {
        var samples = new List<float>();
        foreach (var part in parts)
        {
            var count = Math.Abs(part) * Rate / 1000;
            for (var i = 0; i < count; i++)
            {
                samples.Add(part > 0 ? 0.3f * MathF.Sin(2 * MathF.PI * 220 * samples.Count / Rate) : 0f);
            }
        }

        var file = Path.Combine(_folder, name + ".wav");
        new WaveFile().WritePcm16(file, samples.ToArray(), Rate);
        return file;
    }

    [Fact]
    public void LeadingTrailingAndLongInnerSilencesAreCut()
    {
        // 0.9 s before, a 1.45 s pause between two sentences (measured in a real Supertonic clip), 0.85 s after.
        var file = Clip("a", -900, 2000, -1450, 1500, -850);
        var before = new WaveFile().DurationMs(file);

        var after = new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file);

        after.ShouldNotBeNull();
        var gaps = new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Gaps(file);
        gaps[0].ShouldBeLessThanOrEqualTo(NarrationGaps.LeadKeepMs + NarrationGaps.WindowMs);
        gaps[^1].ShouldBeLessThanOrEqualTo(NarrationGaps.TailKeepMs + NarrationGaps.WindowMs);
        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).LongestGapMs(file).ShouldBeLessThanOrEqualTo(NarrationGaps.MaxPauseMs + NarrationGaps.WindowMs);
        after!.Value.ShouldBe(new WaveFile().DurationMs(file));
        (before - after.Value).ShouldBeGreaterThan(2_000, "about 0.84 + 1.0 + 0.65 s of dead air go");
        after.Value.ShouldBeGreaterThanOrEqualTo(3_500, "the spoken 3.5 s stay whole");
    }

    [Fact]
    public void ShortNaturalPausesStay()
    {
        var file = Clip("b", 1000, -200, 1000);
        var before = new WaveFile().DurationMs(file);

        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file).ShouldBe(before, "a 0.2 s comma pause and no edges: nothing to cut");
    }

    [Fact]
    public void AnInnerPauseIsCutToAQuarterSecond()
    {
        // 0.1.62: a 0.45 s pause (the old limit) is now too long; it becomes 0.25 s.
        var file = Clip("b2", 1000, -450, 1000);

        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file).ShouldNotBeNull();

        var gaps = new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Gaps(file);
        gaps.Count.ShouldBe(3);
        gaps[1].ShouldBeInRange(NarrationGaps.MaxPauseMs - NarrationGaps.WindowMs, NarrationGaps.MaxPauseMs + NarrationGaps.WindowMs);
    }

    [Fact]
    public void EveryCutAndBothEndsFadeSoNothingClicks()
    {
        // A tone that starts and stops at full loudness on the first and last sample, and a long pause cut in its middle.
        var file = Clip("f", 500, -1000, 500);

        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file).ShouldNotBeNull();

        var (samples, rate) = new WaveFile().ReadMonoPcm16(file);
        var fade = rate * NarrationGaps.FadeMs / 1000;
        samples[0].ShouldBe(0f);
        samples[^1].ShouldBe(0f);
        // Through the fade the loudness only grows from zero: no sample at its start is near the tone's 0.3.
        samples.Take(fade / 4).Max(v => Math.Abs(v)).ShouldBeLessThan(0.3f * 0.3f);
        samples.TakeLast(fade / 4).Max(v => Math.Abs(v)).ShouldBeLessThan(0.3f * 0.3f);
        // Past the fade the tone is untouched.
        samples.Skip(fade).Take(rate / 100).Max(v => Math.Abs(v)).ShouldBeGreaterThan(0.29f);
    }

    [Fact]
    public void TrimmingTwiceChangesNothing()
    {
        var file = Clip("c", -700, 800, -1200, 800, -700);
        var once = new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file);

        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file).ShouldBe(once);
    }

    [Fact]
    public void ASilentClipKeepsOneShortPause()
    {
        var file = Clip("d", -3000);

        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file).ShouldBe(NarrationGaps.MaxPauseMs);
    }

    [Fact]
    public void AnUnknownFormatIsLeftAsItIs()
    {
        // 8-bit PCM: not what any voice writes.
        var file = Path.Combine(_folder, "e.wav");
        var format = new byte[16];
        BitConverter.GetBytes((short)1).CopyTo(format, 0);
        BitConverter.GetBytes((short)1).CopyTo(format, 2);
        BitConverter.GetBytes(8000).CopyTo(format, 4);
        BitConverter.GetBytes(8000).CopyTo(format, 8);
        BitConverter.GetBytes((short)1).CopyTo(format, 12);
        BitConverter.GetBytes((short)8).CopyTo(format, 14);
        new WaveFile().Write(file, format, new byte[8000]);

        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(file).ShouldBeNull();
        new WaveFile().DurationMs(file).ShouldBe(1000);
        new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Gaps(file).ShouldBeEmpty();
    }

    [Fact]
    public void TheTimelineOfTrimmedScenesHasNoGapAboveTheThreshold()
    {
        // Three scenes as a voice gave them: each with silence around and inside its words.
        var clips = new[]
        {
            Clip("s1", -800, 3000, -1500, 2000, -900),
            Clip("s2", -600, 2500, -700),
            Clip("s3", -1000, 4000, -1200, 1000, -1000),
        };
        foreach (var clip in clips)
        {
            new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Trim(clip).ShouldNotBeNull();
        }

        var input = RenderInputBuilder.Build("t", "tr",
            clips.Select((c, i) => new RenderSceneSource("v" + i, "c" + i, string.Empty, new WaveFile().DurationMs(c))).ToList(), 1080, 1920, 30);

        // Scenes follow one another without a hole, each as long as its narration (one frame of rounding), only the last one has the closing.
        var frame = 0;
        for (var i = 0; i < input.Scenes.Count; i++)
        {
            var scene = input.Scenes[i];
            scene.StartFrame.ShouldBe(frame);
            frame += scene.FrameCount;
            var audio = new WaveFile().DurationMs(clips[i]) / 1000.0;
            var extra = i == input.Scenes.Count - 1 ? RenderTiming.ClosingMs / 1000.0 : 0;
            scene.DurationSeconds.ShouldBeInRange(audio + extra - 0.001, audio + extra + (1.0 / 30) + 0.001);
        }

        // What a viewer hears at every scene change: the tail of one clip and the lead of the next.
        for (var i = 0; i < clips.Length; i++)
        {
            new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).LongestGapMs(clips[i]).ShouldBeLessThanOrEqualTo(NarrationGaps.MaxPauseMs + NarrationGaps.WindowMs);
            if (i > 0)
            {
                (new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Gaps(clips[i - 1])[^1] + new NarrationSilence(new TMConcept.Core.Speech.WaveFile()).Gaps(clips[i])[0])
                    .ShouldBeLessThanOrEqualTo(NarrationGaps.MaxPauseMs, "the pause at a scene change is short too");
            }
        }
    }
}
