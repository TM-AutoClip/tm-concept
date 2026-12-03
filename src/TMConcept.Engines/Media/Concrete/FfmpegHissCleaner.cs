using Microsoft.Extensions.Logging;
using TMConcept.Core.Components;
using TMConcept.Core.Music;
using TMConcept.Core.Tools;

namespace TMConcept.Engines.Media;

/// <summary>
/// "Sesi temizle" with ffmpeg's FFT denoiser (music 5, 3 Dec 2026; <c>afftdn</c>, part of the app's ffmpeg, a separate program; no model, no
/// download beyond ffmpeg, on the processor): a steady broadband hiss is lowered by up to 12 dB per frequency band against a white-noise floor
/// of −50 dB, ffmpeg's own defaults. They kept the music best of the settings tried on fixtures (music 5): hiss at −55 dBFS went to −67 dBFS
/// and at −72 to −84, with the music closer to the clean original than before (signal to error 38 → 47 dB); its noise-tracking mode
/// (<c>tn=1</c>) did not lower the hiss at all there and its gain smoothing (<c>gs</c>) cost the music. This is the gentle cleaner;
/// noisereduce (the optional component) lowers far more hiss and changes the music more. Written as 24-bit FLAC at the piece's own rate.
/// </summary>
public sealed class FfmpegHissCleaner(IMusicCleanFiles files, IToolLocator tools, ILogger<FfmpegHissCleaner> logger) : MusicCleanerBase
{
    /// <summary>The filter (ffmpeg's defaults written out, so a later ffmpeg with other defaults cleans the same).</summary>
    public const string Filter = "afftdn=nr=12:nf=-50:nt=w";

    /// <inheritdoc />
    public override string Key => "ffmpeg-afftdn";

    /// <inheritdoc />
    public override IReadOnlyList<string> Components { get; } = [ComponentCodes.Ffmpeg];

    /// <inheritdoc />
    public override bool Ready => tools.Status(ToolKind.Ffmpeg).Ready;

    /// <inheritdoc />
    protected override async Task CleanCoreAsync(string input, string output, string work, CancellationToken cancellationToken)
    {
        await files.FilterAsync(input, Filter, output, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("My music: cleaned with {Filter}", Filter);
    }
}
