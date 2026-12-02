using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TMConcept.Speech.Chatterbox;

namespace TMConcept.Speech.Speech;

/// <summary>Chatterbox Multilingual V3 as ONNX graphs (ONNX Runtime, the app's own decoding loop).</summary>
internal sealed class ChatterboxWorkerModel(Core.Speech.IWaveFile waves) : IWorkerModel
{
    /// <inheritdoc />
    public int Order => 1;

    /// <inheritdoc />
    public bool IsHere() => File.Exists(ChatterboxModel.DecoderFile) && File.Exists(ChatterboxModel.LanguageModelFile);

    /// <inheritdoc />
    public IWorkerSession Load(string libraryFolder, int threads, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        var loading = Stopwatch.StartNew();
        var chatterbox = new ChatterboxSynthesizer(libraryFolder, threads);
        logger.LogInformation("Chatterbox loaded in {Ms} ms (ONNX Runtime {Version}): {Graphs}", loading.ElapsedMilliseconds, chatterbox.RuntimeVersion,
            chatterbox.LoadTimes);
        return new ChatterboxWorkerSession(chatterbox, waves);
    }
}
