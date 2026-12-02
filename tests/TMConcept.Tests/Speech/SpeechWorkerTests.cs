using System.Text;
using System.Text.Json.Nodes;
using Shouldly;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Core.Speech;
using TMConcept.Core.Tools;
using TMConcept.Engines.Tools;
using TMConcept.Speech.Speech;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Speech;

public sealed class SpeechWorkerTests
{
    [Fact]
    public void TheWorkerProcessContainerHasOneModelPerKindInTheOrderTheWorkerAsks()
    {
        // 0.1.84: the speech worker's own container (what Program builds for --speech-worker), checked the same way.
        var services = new ServiceCollection();
        new SpeechWorkerModule().Register(services);
        using var container = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        var models = container.GetServices<IWorkerModel>().ToList();
        models.Select(m => m.GetType().Name).ShouldBe(["EmbeddingWorkerModel", "ChatterboxWorkerModel", "AhenkCepWorkerModel", "SherpaWorkerModel"]);
        models.Select(m => m.Order).ShouldBeUnique();
        var worker = container.GetRequiredService<ISpeechWorker>().ShouldBeOfType<SpeechWorker>();
        worker.Models.Last().ShouldBeOfType<SherpaWorkerModel>("the sherpa-onnx voice is asked last");
        worker.Models.Last().IsHere().ShouldBeTrue("it takes any folder, as the worker did before the other models came");
        container.GetRequiredService<ISherpaLibrary>().ShouldBeSameAs(container.GetRequiredService<ISherpaLibrary>(), "the libraries' resolver is set once per process");
    }

    [Fact]
    public void AnEmbeddingRequestToAVoiceAndASpeechRequestToTheEmbeddingModelAreRefused()
    {
        var voice = new SherpaWorkerSession(null!, new TMConcept.Core.Speech.WaveFile());
        var refused = voice.Embed(["a"]);
        refused.Ok.ShouldBeFalse();
        refused.Code.ShouldBe("engine");
        refused.Error.ShouldBe("This worker holds a voice, not the embedding model.");

        var embedder = new EmbeddingWorkerSession(null!, new TMConcept.Core.Speech.WaveFile());
        var noVoice = embedder.Speak(new SpeechWorkerRequest("a", "tr", 0, 1, 8, "x.wav"), NullLogger.Instance);
        noVoice.Ok.ShouldBeFalse();
        noVoice.Error.ShouldBe("This worker holds the embedding model, not a voice.");
    }

    // The worker as the worker process's container builds it.
    private static ISpeechWorker Worker()
    {
        var services = new ServiceCollection();
        new SpeechWorkerModule().Register(services);
        return services.BuildServiceProvider().GetRequiredService<ISpeechWorker>();
    }

    [Fact]
    public void AWrittenWaveHasTheRightLengthAndFormat()
    {
        using var paths = new TempPaths();
        var file = Path.Combine(paths.WorkDirectory, "sub", "one-second.wav");
        var samples = Enumerable.Range(0, 24_000).Select(i => (float)Math.Sin(i / 10.0) * 1.5f).ToArray();

        new WaveFile().WritePcm16(file, samples, 24_000);

        new WaveFile().DurationMs(file).ShouldBe(1000);
        var bytes = File.ReadAllBytes(file);
        bytes.Length.ShouldBe(44 + (24_000 * 2));
        BitConverter.ToInt16(bytes, 22).ShouldBe((short)1);
        BitConverter.ToInt16(bytes, 34).ShouldBe((short)16);
        bytes.Skip(44).Chunk(2).Select(b => BitConverter.ToInt16(b)).Max().ShouldBe(short.MaxValue);
    }

    [Fact]
    public void TheWorkerRefusesWrongArguments()
    {
        using var error = new StringWriter();

        Worker().Run([SpeechWorker.Argument], new MemoryStream(), new MemoryStream(), error, NullLogger.Instance).ShouldBe(2);

        error.ToString().ShouldContain("usage");
    }

    [Fact]
    public void WithoutItsLibrariesTheWorkerAnswersOnceWithTheReasonAndStops()
    {
        using var paths = new TempPaths();
        var request = """{"text":"Merhaba dünya","language":"tr","speaker":0,"speed":1,"steps":8,"outputWav":"x.wav"}""" + "\n" + "{}\n";
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(request));
        using var output = new MemoryStream();
        using var error = new StringWriter();

        var exit = Worker().Run([SpeechWorker.Argument, Path.Combine(paths.ToolsDirectory, "none"), "2"], input, output, error, NullLogger.Instance);

        exit.ShouldBe(3);
        var lines = Encoding.UTF8.GetString(output.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBe(1);
        var reply = JsonNode.Parse(lines[0])!;
        reply["ok"]!.GetValue<bool>().ShouldBeFalse();
        reply["code"]!.GetValue<string>().ShouldBe("model");
        reply["error"]!.GetValue<string>().ShouldContain("missing");
        error.ToString().ShouldContain("FileNotFoundException");
    }

    [Fact]
    public void TheSpeechLibrariesArePinnedForEverySupportedComputerAndNeverTakenFromThePath()
    {
        foreach (var rid in new[] { "win-x64", "linux-x64", "linux-arm64" })
        {
            var archive = ToolManifest.Archives.Single(a => a.Tool == ToolKind.SpeechRuntime && a.Rid == rid);
            archive.Version.ShouldBe(ToolManifest.SherpaVersion);
            archive.Url.Host.ShouldBe("github.com");
            archive.Url.AbsolutePath.ShouldStartWith("/k2-fsa/sherpa-onnx/releases/download/v" + ToolManifest.SherpaVersion + "/");
            archive.Sha256.Length.ShouldBe(64);
            archive.ExecutablePath.ShouldEndWith(rid == "win-x64" ? "sherpa-onnx-c-api.dll" : "libsherpa-onnx-c-api.so");
        }

        ToolManifest.Libraries.ShouldContain(ToolKind.SpeechRuntime);
    }

    [Fact]
    public async Task AVoiceModelFromAnEarlierVersionIsInstalledButNotReadyWithoutTheLibraries()
    {
        using var paths = new TempPaths();
        var installer = new SpeechModelInstaller(paths, null!, null!, NullLogger<SpeechModelInstaller>.Instance);
        var folder = installer.Folder(SpeechModels.Supertonic);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, SpeechModels.Supertonic.ExecutablePath), "{}", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(Path.GetDirectoryName(folder)!, ".installed"), "x", TestContext.Current.CancellationToken);
        var tools = new FixedTools(false);
        using var worker = new SpeechWorkerClient(null!, NullLogger<SpeechWorkerClient>.Instance);
        var engine = new SupertonicSpeechEngine(installer, tools, worker, NullLogger<SupertonicSpeechEngine>.Instance);

        engine.ModelInstalled.ShouldBeTrue();
        engine.Ready.ShouldBeFalse();
        var error = await Should.ThrowAsync<SpeechException>(() => engine.SynthesizeAsync(new SpeechRequest("a", "tr", "0", 1, "a.wav"), CancellationToken.None));
        error.Code.ShouldBe("missing");
        error.Message.ShouldContain("sherpa-onnx");

        tools.Ready = true;
        engine.Ready.ShouldBeTrue();
    }

    private sealed class FixedTools(bool ready) : StatusOnlyTools
    {
        public bool Ready { get; set; } = ready;

        public override ToolStatus Status(ToolKind tool) => new(tool, Ready, "2.0.1", Ready ? "lib/libsherpa-onnx-c-api.so" : string.Empty, "app");
    }
}
