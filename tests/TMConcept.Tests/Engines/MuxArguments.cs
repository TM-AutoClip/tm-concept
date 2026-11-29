using TMConcept.Core.Media;
using TMConcept.Engines.Media;

namespace TMConcept.Tests.Engines;

/// <summary>The mux's ffmpeg arguments with the app's parts (as DesktopServices registers them), for the tests that compare them.</summary>
internal static class MuxArguments
{
    /// <summary>The parts of the mux in the app.</summary>
    public static IReadOnlyList<IMuxFilterPart> Parts { get; } =
        [new NarrationMixPart(), new SubtitleBurnPart(), new PhotoOverlayPart(), new FadeTransitionPart(), new MusicBedPart()];

    /// <summary>The arguments with only an ASS file (or none) over the video.</summary>
    public static IReadOnlyList<string> Of(string silentVideo, IReadOnlyList<(string Wav, long StartMs)> clips, string? assFile, IReadOnlyList<long> fadesMs,
        string output) => Of(silentVideo, clips, new MuxOverlay(assFile), fadesMs, output);

    /// <summary>The arguments of one mux.</summary>
    public static IReadOnlyList<string> Of(string silentVideo, IReadOnlyList<(string Wav, long StartMs)> clips, MuxOverlay overlay, IReadOnlyList<long> fadesMs,
        string output, MuxMusic? music = null) =>
        new FfmpegMuxCommand(Parts).Arguments(new MuxRequest(silentVideo, [.. clips.Select(c => new MuxClip(c.Wav, c.StartMs))], overlay, music, fadesMs, output));
}
