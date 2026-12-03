using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Core.Hardware;
using TMConcept.Core.Music;
using TMConcept.Core.Tools;
using TMConcept.Speech.Components;
using TMConcept.Speech.Music;
using TMConcept.Speech.Python;
using TMConcept.Tests.Desktop;
using TMConcept.Tests.Fakes;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Speech;

/// <summary>
/// Music 5 (3 Dec 2026): the music scripts write a piece exactly as the model made it (one writer, float, no gain, no clipping: the app levels
/// it once), and "Sesi temizle"'s optional noisereduce component is its own fully pinned processor environment, never part of anything else,
/// installed only through the cleaner's confirmation; its cleaner reads the piece, runs its script and writes the copy in that order, and a
/// failed or silent run is a cleaning failure with the script's own line (review of music 5). No Python and no ffmpeg run here.
/// </summary>
public sealed class SoundCleanTests : IDisposable
{
    private readonly TempPaths _paths = new();

    public void Dispose() => _paths.Dispose();

    [Fact]
    public void EveryMusicScriptWritesThePieceAsMadeThroughTheOneWriter()
    {
        var files = new PythonFiles();
        var scripts = files.Scripts.Where(s => s.StartsWith("music_", StringComparison.Ordinal) && s.EndsWith(".py", StringComparison.Ordinal)).ToList();
        scripts.Count.ShouldBe(7, "AudioLDM 2, DiffRhythm, MAGNeT, MusicGen, SongGeneration, YuE, YuE2");
        foreach (var script in scripts)
        {
            var text = System.Text.Encoding.UTF8.GetString(files.Read(script));
            text.ShouldContain("write_piece(", Case.Sensitive, script);
            text.ShouldNotContain("PCM_16", Case.Sensitive, script + ": no rounding to 16 bits before the app's level");
            text.ShouldNotContain("normalize_audio", Case.Sensitive, script + ": audiocraft's loudness normaliser lifted and clipped");
            text.ShouldNotContain("np.clip(", Case.Sensitive, script + ": no clipping at +-1");
            text.ShouldNotContain("/ peak", Case.Sensitive, script + ": no peak normalisation");
        }

        var writer = System.Text.Encoding.UTF8.GetString(files.Read("tmc_music.py"));
        writer.ShouldContain("subtype=\"FLOAT\"");
        writer.ShouldContain("np.isfinite", Case.Sensitive, "a broken run stops instead of reaching the level as noise");
        System.Text.Encoding.UTF8.GetString(files.Read("music_yue.py")).ShouldContain("\"--rescale\"", Case.Sensitive,
            "YuE-exllamav2's --rescale only scales down; without it the mix is clamped at +-0.99");
    }

    [Fact]
    public void TheNoiseReduceComponentIsItsOwnPinnedProcessorEnvironmentWithoutPyTorch()
    {
        var environment = LocalMusicEnvironments.SoundClean;
        var files = new PythonFiles();
        environment.ProcessorOnly.ShouldBeTrue();
        environment.UsesPyTorch.ShouldBeFalse("declared on the environment (review of music 5), not read from its package names");
        LocalMusicEnvironments.MusicGen.UsesPyTorch.ShouldBeTrue("a music family's environment names its PyTorch build");
        files.HasLock(environment, PythonPins.CpuBackend).ShouldBeTrue();
        files.HasLock(environment, environment.CudaBackend).ShouldBeFalse("no card build: it runs on the processor");
        files.ExcludeNewer(environment, PythonPins.CpuBackend).ShouldBe("2026-11-01T00:00:00Z");
        var packages = files.Lock(environment, PythonPins.CpuBackend).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')).ToList();
        packages.ShouldAllBe(p => p.Contains("==", StringComparison.Ordinal), "every package at an exact version");
        packages.ShouldContain("noisereduce==3.0.3");
        packages.ShouldNotContain(p => p.StartsWith("torch", StringComparison.Ordinal), "no PyTorch");

        var installer = new PythonInstaller(new PythonLayout(_paths), new NoTools(), null!, new FakeGpu(GpuReport.None), NullLogger<PythonInstaller>.Instance, files);
        var component = new SoundCleanComponentSource(installer, new PythonLayout(_paths)).Components.ShouldHaveSingleItem();
        component.Code.ShouldBe(PythonEnvironmentComponent.CodeOf("soundclean"));
        component.DependsOn.ShouldBe([ComponentCodes.Python]);
        component.Supported.ShouldBeTrue("a computer without an NVIDIA card can clean too");
        component.Ready.ShouldBeFalse("never installed by itself");
        var download = component.Downloads().ShouldHaveSingleItem();
        download.Name.ShouldNotContain("PyTorch");
        download.Host.ShouldBe("pypi.org");
    }

    [Fact]
    public void TheNoiseReduceCleanerNeedsItsEnvironmentAndFfmpegAndRunsItsShippedScript()
    {
        NoiseReduceCleaner.Arguments("s.py", "in.wav", "out.wav", "work").ShouldBe(["-X", "utf8", "-I", "s.py", "--in", "in.wav", "--out", "out.wav", "--work", "work"]);
        new PythonFiles().Scripts.ShouldContain(NoiseReduceCleaner.Script);
        var script = System.Text.Encoding.UTF8.GetString(new PythonFiles().Read(NoiseReduceCleaner.Script));
        script.ShouldContain("stationary=True");
        script.ShouldContain("subtype=\"FLOAT\"");

        var installer = new PythonInstaller(new PythonLayout(_paths), new NoTools(), null!, new FakeGpu(GpuReport.None), NullLogger<PythonInstaller>.Instance,
            new PythonFiles());
        var cleaner = new NoiseReduceCleaner(null!, installer, new PythonLayout(_paths), new NoTools(), null!, NullLogger<NoiseReduceCleaner>.Instance);
        cleaner.Components.ShouldBe([PythonEnvironmentComponent.CodeOf("soundclean"), ComponentCodes.Ffmpeg], "its environment and ffmpeg (it reads any format)");
        cleaner.Ready.ShouldBeFalse("not installed: the page asks before anything is downloaded");
        cleaner.NameKey.ShouldBe("music.cleaner.noisereduce");
    }

    [Fact]
    public async Task TheNoiseReduceCleanerReadsThePieceRunsItsScriptAndWritesTheCopyInThatOrder()
    {
        var steps = new List<string>();
        var runner = new FakeCleanScriptRunner(steps) { WritesCleaned = true, Lines = ["TMC: loading noisereduce", "TMC: done"] };
        var (input, output, work) = Files();

        await NoiseReduce(steps, runner).CleanAsync(input, output, work, TestContext.Current.CancellationToken);

        steps.ShouldBe(["decode piece.mp3 -> source.wav", "run clean_noisereduce.py source.wav -> cleaned.wav", "encode cleaned.wav -> cleaned.flac"],
            "ffmpeg reads any format as float, the script cleans the samples, ffmpeg writes the 24-bit FLAC");
        var start = runner.Starts.ShouldHaveSingleItem();
        start.Program.ShouldBe(new PythonLayout(_paths).EnvironmentPython(LocalMusicEnvironments.SoundClean.Key), "the soundclean environment's own Python");
        start.Arguments.ShouldBe(NoiseReduceCleaner.Arguments(Path.Combine(new PythonLayout(_paths).ScriptsFolder, NoiseReduceCleaner.Script),
            Path.Combine(work, "source.wav"), Path.Combine(work, "cleaned.wav"), work));
        start.WorkingDirectory.ShouldBe(work, "its temporary files stay in the run's work folder");
        File.Exists(Path.Combine(new PythonLayout(_paths).ScriptsFolder, NoiseReduceCleaner.Script)).ShouldBeTrue("the shipped script is written before it runs");
        File.Exists(output).ShouldBeTrue();
    }

    [Fact]
    public async Task AFailedOrSilentScriptRunIsACleaningFailureWithTheScriptsOwnLine()
    {
        var steps = new List<string>();
        var (input, output, work) = Files();
        var failed = new FakeCleanScriptRunner(steps)
        {
            ExitCode = 2,
            Output = "Traceback (most recent call last):" + Environment.NewLine + "TMC-E-SHORT: the piece is too short to learn its noise from (900 samples)",
        };

        var error = await Should.ThrowAsync<MusicGenerationException>(() => NoiseReduce(steps, failed).CleanAsync(input, output, work, TestContext.Current.CancellationToken));

        error.Code.ShouldBe(MusicFailure.Cleaning);
        error.Message.ShouldBe("noisereduce ended with 2: TMC-E-SHORT: the piece is too short to learn its noise from (900 samples)");
        steps.ShouldNotContain(s => s.StartsWith("encode", StringComparison.Ordinal), "nothing is written after a failed run");
        File.Exists(output).ShouldBeFalse();

        steps.Clear();
        var silent = new FakeCleanScriptRunner(steps) { ExitCode = 0, WritesCleaned = false };
        error = await Should.ThrowAsync<MusicGenerationException>(() => NoiseReduce(steps, silent).CleanAsync(input, output, work, TestContext.Current.CancellationToken));

        error.Code.ShouldBe(MusicFailure.Cleaning, "exit 0 without its cleaned file is no success (rule 17)");
        error.Message.ShouldStartWith("noisereduce ended with 0");
        steps.ShouldNotContain(s => s.StartsWith("encode", StringComparison.Ordinal));
    }

    /// <summary>A piece to clean (any format: ffmpeg reads it) and the run's cleaned copy and work folder.</summary>
    private (string Input, string Output, string Work) Files()
    {
        var input = Path.Combine(_paths.DataDirectory, "piece.mp3");
        Directory.CreateDirectory(_paths.DataDirectory);
        File.WriteAllBytes(input, [0x49, 0x44, 0x33, 1]);
        var work = Path.Combine(_paths.WorkDirectory, MusicGenerationRules.CleanWorkFolder, "run");
        return (input, Path.Combine(work, MusicGenerationRules.CleanedName), work);
    }

    /// <summary>The noisereduce cleaner over fake files and a fake script run (its environment's state is not read when it cleans).</summary>
    private NoiseReduceCleaner NoiseReduce(List<string> steps, FakeCleanScriptRunner runner)
    {
        var files = new PythonFiles();
        var installer = new PythonInstaller(new PythonLayout(_paths), new NoTools(), null!, new FakeGpu(GpuReport.None), NullLogger<PythonInstaller>.Instance, files);
        return new NoiseReduceCleaner(new FakeMusicCleanFiles(steps), installer, new PythonLayout(_paths), new NoTools(), runner, NullLogger<NoiseReduceCleaner>.Instance);
    }

    /// <summary>No tool installed (the component's state does not read any).</summary>
    private sealed class NoTools : StatusOnlyTools
    {
        public override ToolStatus Status(ToolKind tool) => new(tool, false, string.Empty, string.Empty, string.Empty);
    }
}
