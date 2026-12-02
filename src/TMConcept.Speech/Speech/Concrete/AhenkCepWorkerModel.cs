using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TMConcept.Speech.AhenkCep;

namespace TMConcept.Speech.Speech;

/// <summary>Ahenk Cep (a small Turkish voice, ONNX Runtime) with its text side from the worker's container.</summary>
internal sealed class AhenkCepWorkerModel(IAhenkCepText text, Core.Speech.IWaveFile waves) : IWorkerModel
{
    /// <inheritdoc />
    public int Order => 2;

    /// <inheritdoc />
    public bool IsHere() => File.Exists(AhenkCepModel.StepFile) && File.Exists(AhenkCepModel.DecoderFile);

    /// <inheritdoc />
    public IWorkerSession Load(string libraryFolder, int threads, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        var loading = Stopwatch.StartNew();
        var ahenk = new AhenkCepSynthesizer(libraryFolder, threads, text);
        logger.LogInformation("Ahenk Cep loaded in {Ms} ms (ONNX Runtime {Version})", loading.ElapsedMilliseconds, ahenk.RuntimeVersion);
        return new AhenkCepWorkerSession(ahenk, waves);
    }
}
