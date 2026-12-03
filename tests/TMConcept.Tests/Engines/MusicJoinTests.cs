using Shouldly;
using TMConcept.Core.Music;
using TMConcept.Engines.Media;

namespace TMConcept.Tests.Engines;

/// <summary>
/// Music 1 (2 Dec 2026): the pieces of one length are joined by ffmpeg with a triangular cross-fade each, at 48 kHz stereo whatever the model
/// wrote, cut at exactly the asked length with a short fade at its end, as a float WAV (review of music 5; the level step writes the FLAC).
/// The arguments only; ffmpeg does not run (<see cref="MusicLevelTests"/> joins with the real one).
/// </summary>
public sealed class MusicJoinTests
{
    [Fact]
    public void ThreePiecesAreJoinedWithTwoCrossFadesAndCutAtTheAskedLength()
    {
        var arguments = FfmpegMusicJoiner.Arguments(["a.wav", "b.wav", "c.wav"], 2, 60, MusicGenerationRules.EndFadeSeconds, "joined.wav").ToList();

        arguments.Count(a => a == "-i").ShouldBe(3);
        var filter = arguments[arguments.IndexOf("-filter_complex") + 1];
        // Music 5: each piece resampled once with the steeper filter (its images ≥ 121 dB down up to 7 kHz instead of 40 dB).
        filter.ShouldContain("[0:a]aresample=48000:" + MusicGenerationRules.ResamplerOptions + ",aformat=sample_fmts=fltp:channel_layouts=stereo[p0]");
        filter.ShouldContain("[p0][p1]acrossfade=d=2:c1=tri:c2=tri[j1]");
        filter.ShouldContain("[j1][p2]acrossfade=d=2:c1=tri:c2=tri[j2]");
        filter.ShouldEndWith("[j2]atrim=duration=60,afade=t=out:st=59:d=1[out]");
        arguments.TakeLast(5).ShouldBe(["-map", "[out]", "-c:a", "pcm_f32le", "joined.wav"],
            "review of music 5: a float intermediate, nothing over full scale clipped before the level writes the 24-bit FLAC");
        Should.Throw<ArgumentException>(() => FfmpegMusicJoiner.Arguments(["a.wav"], 2, 60, 1, "o.flac"), "one piece is never joined");
    }

    [Fact]
    public void AShortPiecesCrossFadeIsWrittenWithADotWhateverTheCulture()
    {
        var culture = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
        try
        {
            var arguments = FfmpegMusicJoiner.Arguments(["a.wav", "b.wav"], 1.5, 12, 1, "o.flac").ToList();
            var filter = arguments[arguments.IndexOf("-filter_complex") + 1];
            filter.ShouldContain("acrossfade=d=1.5:");
            filter.ShouldNotContain("1,5");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = culture;
        }
    }
}
