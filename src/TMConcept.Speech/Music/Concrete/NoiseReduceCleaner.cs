using Microsoft.Extensions.Logging;
using TMConcept.Core.Components;
using TMConcept.Core.Music;
using TMConcept.Core.Processes;
using TMConcept.Core.Tools;
using TMConcept.Speech.Components;
using TMConcept.Speech.Python;

namespace TMConcept.Speech.Music;

/// <summary>
/// "Sesi temizle" with noisereduce (music 5, 3 Dec 2026; MIT, spectral gating on the processor; the optional component
/// <see cref="LocalMusicEnvironments.SoundClean"/>, installed only after a yes): the piece is read as a float WAV by ffmpeg
/// (<see cref="IMusicCleanFiles"/>: any format Müziklerim holds), cleaned by <c>clean_noisereduce.py</c> in the soundclean environment
/// (its quietest tenth as the noise, lowered by 80 %), and written as 24-bit FLAC. The stronger cleaner: on fixtures it lowered hiss by 13 to
/// 29 dB where ffmpeg's <c>afftdn</c> lowered it by 12, and it changes the music more (music 5 measurement). Research (3 Dec 2026, licences
/// read): the open neural denoisers that run locally (DeepFilterNet MIT/Apache-2.0, ClearerVoice MossFormer2 Apache-2.0, SGMSE+ MIT, RNNoise)
/// are trained on speech and take music for noise; the music restorers are not a fit (Apollo: lossy-codec repair, CC BY-SA 4.0; the
/// historical-recordings U-Net: weights without a stated licence, TensorFlow on CUDA 10.1), so the best fit for a made piece's steady hiss
/// is spectral gating: ffmpeg's own and this one. The script's stage lines go to the log; a failed run writes its tail to the log and its own
/// failure line into the error (<see cref="LocalMusicOutput"/>).
/// </summary>
public sealed class NoiseReduceCleaner(IMusicCleanFiles files, IPythonInstaller installer, IPythonLayout layout, IToolLocator tools, IProcessRunner runner,
    ILogger<NoiseReduceCleaner> logger) : MusicCleanerBase
{
    /// <summary>The script shipped with the app (Python/Files).</summary>
    public const string Script = "clean_noisereduce.py";

    /// <inheritdoc />
    public override string Key => "noisereduce";

    /// <inheritdoc />
    public override IReadOnlyList<string> Components { get; } = [PythonEnvironmentComponent.CodeOf(LocalMusicEnvironments.SoundClean.Key), ComponentCodes.Ffmpeg];

    /// <inheritdoc />
    public override bool Ready => installer.EnvironmentReady(LocalMusicEnvironments.SoundClean) && tools.Status(ToolKind.Ffmpeg).Ready;

    /// <summary>The run's arguments (pure).</summary>
    public static IReadOnlyList<string> Arguments(string script, string input, string output, string work) =>
        ["-X", "utf8", "-I", script, "--in", input, "--out", output, "--work", work];

    /// <inheritdoc />
    protected override async Task CleanCoreAsync(string input, string output, string work, CancellationToken cancellationToken)
    {
        var source = Path.Combine(work, "source.wav");
        var cleaned = Path.Combine(work, "cleaned.wav");
        await files.DecodeAsync(input, source, cancellationToken).ConfigureAwait(false);
        await installer.Files.WriteScriptsAsync(layout.ScriptsFolder, cancellationToken).ConfigureAwait(false);
        var variables = new Dictionary<string, string>
        {
            ["PYTHONIOENCODING"] = "utf-8",
            ["PYTHONUNBUFFERED"] = "1",
            ["PYTHONPATH"] = string.Empty,
            ["PYTHONHOME"] = string.Empty,
        };

        // Its temporary files stay under the app's work folder (plan L5), never in the user's %TEMP%.
        foreach (var (name, value) in layout.Temp.Variables())
        {
            variables[name] = value;
        }

        var start = new ProcessStart(layout.EnvironmentPython(LocalMusicEnvironments.SoundClean.Key),
            Arguments(Path.Combine(layout.ScriptsFolder, Script), source, cleaned, work), work) { Environment = variables };
        var result = await runner.RunAsync(start, line =>
        {
            if (line.StartsWith(LocalMusicRunRules.StageMark, StringComparison.Ordinal))
            {
                logger.LogInformation("noisereduce: {Stage}", line[LocalMusicRunRules.StageMark.Length..].Trim());
            }
        }, cancellationToken).ConfigureAwait(false);
        if (result.ExitCode != 0 || !File.Exists(cleaned))
        {
            logger.LogWarning("noisereduce ended with {ExitCode}; its output: {Lines}", result.ExitCode,
                ChildOutput.Detail(result.LastLines, LocalMusicRunRules.LogLines, LocalMusicRunRules.LogCharacters));
            throw new MusicGenerationException($"noisereduce ended with {result.ExitCode}: {LocalMusicOutput.Reason(result.LastLines)}") { Code = MusicFailure.Cleaning };
        }

        await files.EncodeAsync(cleaned, output, cancellationToken).ConfigureAwait(false);
    }
}
