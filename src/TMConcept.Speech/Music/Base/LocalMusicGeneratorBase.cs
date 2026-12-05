using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Processes;
using TMConcept.Speech.Python;

namespace TMConcept.Speech.Music;

/// <summary>
/// A local music family's generator (28 Nov 2026: MusicGen, MAGNeT, AudioLDM 2, DiffRhythm, SongGeneration, YuE): one piece is one run of the
/// family's script, shipped with the app, with the family's own environment, in the piece's folder: <c>python -X utf8 -I &lt;script&gt; --model
/// &lt;model folder&gt; --prompt-file &lt;prompt.txt&gt; --seconds S --seed N --out &lt;piece.wav&gt;</c>, for a family that sings
/// (<see cref="LocalMusicFamily.Lyrics"/>) <c>--lyrics-file &lt;lyrics.txt&gt;</c> (empty for an instrumental piece), for a model that takes a
/// negative prompt (music 2, <see cref="IMusicAbilities.NegativePrompt"/>) <c>--negative-file &lt;negative.txt&gt;</c>, what the family adds
/// (<see cref="FamilyArguments"/>) and, last, the model's own settings (music 1: <c>--key value</c> of its <see cref="IMusicModel"/>, the
/// request's values or the recommended ones). The prompt and the words go in UTF-8 files, never on the command line. Offline: Hugging Face and transformers may not reach the network, the libraries write under the
/// app's folder. The length is the model's longest at most (<see cref="LocalMusicVariant.MaxSeconds"/>; music 1: a longer length is made in
/// pieces joined by a cross-fade, <see cref="IMusicPieceSet"/>). The
/// script's stage lines go to the log as they come, a line every <see cref="MusicGenerationRules.Heartbeat"/> while it runs (time so far, its
/// last line; a cancel writes the last lines too: <see cref="IProcessRunner"/>); its progress lines (0.1.61, <see cref="IMusicProgressParser"/>)
/// go to the request's <see cref="MusicGenerationRequest.Progress"/> as they come and to the log every 10 % of a stage, never into the kept last
/// lines; a failed run writes its whole tail to the log and its own failure line into the error
/// (<see cref="LocalMusicOutput"/>; a card out of memory is <see cref="MusicFailure.Memory"/>). The caller holds the graphics card's lock
/// (<see cref="IMusicPieceRunner"/>). Never tried on a real card by the app's tests (no GPU work in tests).
/// </summary>
public abstract class LocalMusicGeneratorBase(LocalMusicFamily family, LocalMusicStore store, ILocalMusicLayout layout, IPythonInstaller python,
    IPythonLayout pythonLayout, IProcessRunner runner, IMusicProgressParser progress, ILogger logger) : AudioGeneratorBase, ILocalMusicFamilyGenerator
{
    /// <inheritdoc />
    public LocalMusicFamily Family { get; } = family;

    /// <inheritdoc />
    public override AudioKind Kinds => AudioKind.Music;

    /// <summary>Where the family's files are.</summary>
    protected ILocalMusicLayout Layout { get; } = layout;

    /// <inheritdoc />
    protected override bool Makes(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Origin == ModelOrigin.Local && Variant(model.Id) is not null;
    }

    /// <inheritdoc />
    public override bool Ready(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Variant(model.Id) is { } variant && model.Origin == ModelOrigin.Local && python.EnvironmentReady(Family.Environment)
            && store.SourceReady(Family) && store.ModelReady(Family, variant);
    }

    /// <summary>The family's model of the catalog id <paramref name="id"/>; null when it has none.</summary>
    public LocalMusicVariant? Variant(string id) => Family.Variants.FirstOrDefault(v => v.Id == id);

    /// <inheritdoc />
    protected sealed override IMusicModel Describe(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Describe(model, Variant(model.Id) ?? throw new ArgumentException(model.Name + " is not a model of " + Family.Name + ".", nameof(model)));
    }

    /// <summary>The family's sealed music model over <paramref name="model"/> and its family model <paramref name="variant"/> (music 1).</summary>
    protected abstract IMusicModel Describe(CatalogModel model, LocalMusicVariant variant);

    /// <summary>The seconds a piece of <paramref name="variant"/> is made with (1 to its longest).</summary>
    public static int Seconds(LocalMusicVariant variant, int asked)
    {
        ArgumentNullException.ThrowIfNull(variant);
        return Math.Clamp(asked, 1, variant.MaxSeconds);
    }

    /// <summary>
    /// The run's arguments (the words' file when the family sings, the negative prompt's file when the model takes one, then the family's own
    /// ones, then the model's own ones, then its settings' <paramref name="settings"/> last: <see cref="IMusicModel.Arguments"/>).
    /// </summary>
    public IReadOnlyList<string> Arguments(LocalMusicVariant variant, string script, string prompt, int seconds, int seed, string output, string? lyrics,
        IReadOnlyList<string> settings, string? negative = null)
    {
        ArgumentNullException.ThrowIfNull(variant);
        ArgumentNullException.ThrowIfNull(settings);
        return
        [
            "-X", "utf8", "-I", script, "--model", Layout.ModelFolder(Family, variant), "--prompt-file", prompt,
            "--seconds", seconds.ToString(CultureInfo.InvariantCulture), "--seed", seed.ToString(CultureInfo.InvariantCulture), "--out", output,
            .. Family.Lyrics && lyrics is not null ? new[] { "--lyrics-file", lyrics } : [],
            .. negative is not null ? new[] { "--negative-file", negative } : [],
            .. FamilyArguments(variant),
            .. Layout.OptionArguments(Family, variant),
            .. settings,
        ];
    }

    /// <summary>
    /// The variables of a run: offline (Hugging Face, transformers), the libraries' caches under the app's folder, no progress bars (their
    /// carriage returns would fill the log's tail; 0.1.61: the scripts follow the bars they count off screen and print their own progress
    /// lines), PyTorch's expandable memory segments (less fragmentation on a small card), unbuffered
    /// output (0.1.59: the script and its stage processes pass every line on at once, not when a pipe buffer fills), the user's own Python
    /// variables emptied.
    /// </summary>
    public IReadOnlyDictionary<string, string> RunEnvironment()
    {
        var variables = new Dictionary<string, string>
        {
            ["HF_HOME"] = Path.Combine(Layout.Home, "hf"),
            ["HF_HUB_OFFLINE"] = "1",
            ["TRANSFORMERS_OFFLINE"] = "1",
            ["HF_HUB_DISABLE_TELEMETRY"] = "1",
            ["TORCH_HOME"] = Path.Combine(Layout.Home, "torch"),
            ["NUMBA_CACHE_DIR"] = Path.Combine(Layout.Home, "numba"),
            ["TQDM_DISABLE"] = "1",
            ["PYTORCH_CUDA_ALLOC_CONF"] = "expandable_segments:True",
            ["PYTHONIOENCODING"] = "utf-8",
            ["PYTHONUNBUFFERED"] = "1",
            ["PYTHONPATH"] = string.Empty,
            ["PYTHONHOME"] = string.Empty,
        };

        // A killed run's temporary files stay under the app's work folder (emptied at start), not in the user's %TEMP% (plan L5).
        foreach (var (name, value) in pythonLayout.Temp.Variables())
        {
            variables[name] = value;
        }

        return variables;
    }

    /// <inheritdoc />
    public override async Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (Variant(request.Model.Model.Id) is not { } variant || !Ready(request.Model.Model))
        {
            throw new MusicGenerationException($"The local music model {request.Model.Model.Name} is not installed.") { Code = MusicFailure.Missing };
        }

        Directory.CreateDirectory(request.OutputFolder);
        var prompt = Path.Combine(request.OutputFolder, LocalMusicRunRules.PromptFile);
        await File.WriteAllTextAsync(prompt, request.Prompt.Trim(), cancellationToken).ConfigureAwait(false);
        string? lyrics = null;
        if (Family.Lyrics)
        {
            // An instrumental piece gets an empty file: the script then makes its own instrumental structure.
            lyrics = Path.Combine(request.OutputFolder, LocalMusicRunRules.LyricsFile);
            await File.WriteAllTextAsync(lyrics, request.Instrumental ? string.Empty : request.Lyrics.Trim(), cancellationToken).ConfigureAwait(false);
        }

        // Music 2: the negative prompt as the model composed it; a request without one (a video's music) gets the model's recommended one, as
        // the script sent it before music 2.
        var model = Describe(request.Model.Model, variant);
        string? negative = null;
        if (model.Abilities.NegativePrompt)
        {
            negative = Path.Combine(request.OutputFolder, LocalMusicRunRules.NegativeFile);
            var text = request.Negative.Trim().Length > 0 ? request.Negative.Trim() : model.Abilities.RecommendedNegative;
            await File.WriteAllTextAsync(negative, text, cancellationToken).ConfigureAwait(false);
        }

        var output = Path.Combine(request.OutputFolder, LocalMusicRunRules.PieceFile);
        if (File.Exists(output))
        {
            File.Delete(output);
        }

        await python.Files.WriteScriptsAsync(pythonLayout.ScriptsFolder, cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(Layout.Home);
        var seconds = Seconds(variant, request.Seconds);
        var settings = model.Arguments(request.Settings ?? MusicSettingValues.Recommended);
        var start = new ProcessStart(pythonLayout.EnvironmentPython(Family.Environment.Key),
            Arguments(variant, Path.Combine(pythonLayout.ScriptsFolder, Family.Script), prompt, seconds, request.Seed, output, lyrics, settings, negative),
            request.OutputFolder)
        {
            Environment = RunEnvironment(),
            Heartbeat = MusicGenerationRules.Heartbeat,
            ProgressMark = LocalMusicRunRules.ProgressMark,
        };
        logger.LogInformation("{Family}: {Model}, {Seconds} s, seed {Seed}, {Words}, settings {Settings}", Family.Name, variant.Id, seconds, request.Seed,
            lyrics is null ? "no words" : request.Instrumental || request.Lyrics.Trim().Length == 0 ? "instrumental" : "with words",
            settings.Count == 0 ? "none" : string.Join(' ', settings));
        MusicProgress? logged = null;
        var result = await runner.RunAsync(start, line =>
        {
            if (progress.Parse(line) is { } step)
            {
                request.Progress?.Report(step);
                if (step.LogsAfter(logged))
                {
                    logged = step;
                    logger.LogInformation("{Family}: stage {Stage}/{Stages}, {Done}/{Total} {Unit} ({Percent} %)", Family.Name, step.Stage, step.Stages,
                        step.Done, step.Total, step.Unit, step.Percent);
                }
            }
            else if (line.StartsWith(LocalMusicRunRules.StageMark, StringComparison.Ordinal))
            {
                logger.LogInformation("{Family}: {Stage}", Family.Name, line[LocalMusicRunRules.StageMark.Length..].Trim());
            }
        }, cancellationToken).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            // The whole tail goes to the log (a Python traceback names the package and the line); the error names the script's own reason.
            logger.LogWarning("{Family} ended with {ExitCode}; its output: {Lines}", Family.Name, result.ExitCode,
                ChildOutput.Detail(result.LastLines, LocalMusicRunRules.LogLines, LocalMusicRunRules.LogCharacters));
            throw new MusicGenerationException($"{Family.Name} ended with {result.ExitCode}: {LocalMusicOutput.Reason(result.LastLines)}")
            {
                Code = LocalMusicOutput.OutOfMemory(result.LastLines) ? MusicFailure.Memory : MusicFailure.Process,
            };
        }

        return File.Exists(output) && new FileInfo(output).Length > 0
            ? new GeneratedMusic(output, 0, true)
            : throw new MusicGenerationException($"{Family.Name} wrote no piece.") { Code = MusicFailure.Missing };
    }

    /// <summary>The family's own arguments of a run of <paramref name="variant"/> (after the shared ones).</summary>
    protected abstract IReadOnlyList<string> FamilyArguments(LocalMusicVariant variant);
}
